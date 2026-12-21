using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace eQ.ApiInfrastructure.AspNetCore;

/// <summary>Registers the common API infrastructure services.</summary>
public static class ApiInfrastructureServiceCollectionExtensions
{
    /// <summary>Adds the common API response infrastructure.</summary>
    public static ApiInfrastructureBuilder AddApiInfrastructure(
        this IServiceCollection services,
        Action<ApiInfrastructureOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (configure is not null) services.Configure(configure);
        else services.AddOptions<ApiInfrastructureOptions>();

        services.TryAddSingleton<IErrorStatusCodeMapper, DefaultErrorStatusCodeMapper>();
        services.TryAddScoped<ApiResponseResultFilter>();
        services.Configure<MvcOptions>(options => options.Filters.AddService<ApiResponseResultFilter>());
        services.Configure<JsonOptions>(options => ApplyJsonOptions(options.JsonSerializerOptions));
        services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options => ApplyJsonOptions(options.SerializerOptions));
        return new ApiInfrastructureBuilder(services);
    }

    /// <summary>Adds opt-in 401 and 403 response envelopes for authorization middleware.</summary>
    public static ApiInfrastructureBuilder AddApiInfrastructureAuthenticationEnvelope(this ApiInfrastructureBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.Replace(ServiceDescriptor.Singleton<IAuthorizationMiddlewareResultHandler, ApiAuthorizationMiddlewareResultHandler>());
        return builder;
    }

    private static void ApplyJsonOptions(System.Text.Json.JsonSerializerOptions target)
    {
        var source = ApiJsonSerializerOptions.Create();
        target.PropertyNamingPolicy = source.PropertyNamingPolicy;
        target.DefaultIgnoreCondition = source.DefaultIgnoreCondition;
        foreach (var converter in source.Converters) target.Converters.Add(converter);
    }
}

