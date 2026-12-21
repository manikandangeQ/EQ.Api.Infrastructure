using Microsoft.Extensions.DependencyInjection;

namespace eQ.ApiInfrastructure.AspNetCore;

/// <summary>Provides the service collection used by focused API infrastructure registrations.</summary>
public sealed class ApiInfrastructureBuilder
{
    internal ApiInfrastructureBuilder(IServiceCollection services) => Services = services;

    /// <summary>Gets the service collection.</summary>
    public IServiceCollection Services { get; }
}

