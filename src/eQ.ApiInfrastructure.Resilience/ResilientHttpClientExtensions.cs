using System.Net;
using eQ.ApiInfrastructure.AspNetCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;

namespace eQ.ApiInfrastructure.Resilience;

/// <summary>Registers typed HTTP clients with Polly v8 resilience pipelines.</summary>
public static class ResilientHttpClientExtensions
{
    /// <summary>Adds a resilient typed HTTP client.</summary>
    public static IHttpClientBuilder AddResilientHttpClient<TClient>(
        this ApiInfrastructureBuilder builder,
        Action<ResilienceOptions>? configure = null)
        where TClient : class => Configure(builder, builder.Services.AddHttpClient<TClient>(), configure);

    /// <summary>Adds a resilient typed HTTP client with a base address.</summary>
    public static IHttpClientBuilder AddResilientHttpClient<TClient>(
        this ApiInfrastructureBuilder builder,
        Uri baseAddress,
        Action<ResilienceOptions>? configure = null)
        where TClient : class
    {
        ArgumentNullException.ThrowIfNull(baseAddress);
        return Configure(builder, builder.Services.AddHttpClient<TClient>(client => client.BaseAddress = baseAddress), configure);
    }

    /// <summary>Adds a resilient typed HTTP client with primary-handler customization.</summary>
    public static IHttpClientBuilder AddResilientHttpClient<TClient>(
        this ApiInfrastructureBuilder builder,
        Func<IServiceProvider, HttpMessageHandler> primaryHandlerFactory,
        Action<ResilienceOptions>? configure = null)
        where TClient : class
    {
        ArgumentNullException.ThrowIfNull(primaryHandlerFactory);
        return Configure(builder, builder.Services.AddHttpClient<TClient>().ConfigurePrimaryHttpMessageHandler(primaryHandlerFactory), configure);
    }

    private static IHttpClientBuilder Configure(
        ApiInfrastructureBuilder infrastructure,
        IHttpClientBuilder httpClient,
        Action<ResilienceOptions>? configure)
    {
        ArgumentNullException.ThrowIfNull(infrastructure);
        var optionsName = $"eq-{httpClient.Name}";
        infrastructure.Services.AddOptions<ResilienceOptions>(optionsName)
            .Configure(options => configure?.Invoke(options))
            .Validate(options => IsValid(options), "The HTTP resilience options are invalid.")
            .ValidateOnStart();

        httpClient.AddResilienceHandler(optionsName, (pipeline, context) =>
        {
            var options = context.ServiceProvider.GetRequiredService<IOptionsMonitor<ResilienceOptions>>().Get(optionsName);
            context.EnableReloads<ResilienceOptions>(optionsName);
            pipeline.AddTimeout(options.OverallTimeout);
            if (options.EnableBulkhead)
            {
                pipeline.AddConcurrencyLimiter(options.BulkheadPermitLimit, options.BulkheadQueueLimit);
            }

            pipeline.AddCircuitBreaker(new CircuitBreakerStrategyOptions<HttpResponseMessage>
            {
                ShouldHandle = TransientPredicate(),
                FailureRatio = 1.0,
                MinimumThroughput = options.CircuitMinimumThroughput,
                SamplingDuration = options.CircuitSamplingDuration,
                BreakDuration = options.CircuitBreakDuration
            });

            pipeline.AddRetry(new RetryStrategyOptions<HttpResponseMessage>
            {
                ShouldHandle = TransientPredicate(),
                MaxRetryAttempts = options.RetryAttempts,
                Delay = options.RetryBaseDelay,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                DelayGenerator = arguments =>
                {
                    var retryAfter = arguments.Outcome.Result?.Headers.RetryAfter;
                    if (arguments.Outcome.Result?.StatusCode == (HttpStatusCode)429 && retryAfter is not null)
                    {
                        if (retryAfter.Delta is { } delta) return new ValueTask<TimeSpan?>(delta);
                        if (retryAfter.Date is { } date)
                            return new ValueTask<TimeSpan?>(date - DateTimeOffset.UtcNow > TimeSpan.Zero ? date - DateTimeOffset.UtcNow : TimeSpan.Zero);
                    }
                    return new ValueTask<TimeSpan?>((TimeSpan?)null);
                }
            });
            pipeline.AddTimeout(options.AttemptTimeout);
        });
        return httpClient;
    }

    private static bool IsValid(ResilienceOptions options)
    {
        try
        {
            options.Validate();
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static PredicateBuilder<HttpResponseMessage> TransientPredicate() =>
        new PredicateBuilder<HttpResponseMessage>()
            .Handle<HttpRequestException>()
            .HandleResult(response => response.StatusCode == HttpStatusCode.RequestTimeout ||
                (int)response.StatusCode == 429 ||
                (int)response.StatusCode >= 500);
}
