using eQ.ApiInfrastructure.AspNetCore;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace eQ.ApiInfrastructure.Resilience.Tests;

public sealed class ResilienceOptionsTests
{
    [Fact]
    public void Invalid_timeout_configuration_is_rejected()
    {
        var services = new ServiceCollection();
        var builder = services.AddApiInfrastructure();
        var clientBuilder = builder.AddResilientHttpClient<TestClient>(options =>
        {
            options.AttemptTimeout = TimeSpan.FromSeconds(20);
            options.OverallTimeout = TimeSpan.FromSeconds(10);
        });
        using var provider = services.BuildServiceProvider();
        Action resolution = () => provider.GetRequiredService<IOptionsMonitor<ResilienceOptions>>().Get($"eq-{clientBuilder.Name}");
        resolution.Should().Throw<OptionsValidationException>();
    }

    private sealed class TestClient(HttpClient client)
    {
        public HttpClient Client { get; } = client;
    }
}

