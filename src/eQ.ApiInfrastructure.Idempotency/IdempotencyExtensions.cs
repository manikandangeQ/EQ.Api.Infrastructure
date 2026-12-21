using eQ.ApiInfrastructure.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace eQ.ApiInfrastructure.Idempotency;

/// <summary>Registers and activates idempotency middleware.</summary>
public static class IdempotencyExtensions
{
    /// <summary>Adds the default distributed-cache-backed idempotency services.</summary>
    public static ApiInfrastructureBuilder AddApiInfrastructureIdempotency(
        this ApiInfrastructureBuilder builder,
        Action<IdempotencyOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        if (configure is not null) builder.Services.Configure(configure);
        else builder.Services.AddOptions<IdempotencyOptions>();
        builder.Services.TryAddSingleton<IIdempotencyStore, DistributedCacheIdempotencyStore>();
        return builder;
    }

    /// <summary>Adds idempotency middleware to the request pipeline.</summary>
    public static IApplicationBuilder UseApiInfrastructureIdempotency(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.UseMiddleware<IdempotencyMiddleware>();
    }
}
