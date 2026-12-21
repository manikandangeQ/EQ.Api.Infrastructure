using System.Net;
using System.Net.Http.Json;
using eQ.ApiInfrastructure.TestApi;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace eQ.ApiInfrastructure.IntegrationTests;

public sealed class ContractSmokeTests
{
    [Fact]
    public void Package_contract_uses_expected_namespace() =>
        typeof(ApiResponse).Namespace.Should().Be("eQ.ApiInfrastructure");

    [Fact]
    public async Task Validation_failure_uses_the_standard_envelope()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/test/validation", new TestRequest(""));
        response.StatusCode.Should().Be((HttpStatusCode)422);
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse>();
        envelope!.Success.Should().BeFalse();
        envelope.Errors.Should().ContainSingle(error => error.Field == nameof(TestRequest.Name));
    }

    [Fact]
    public async Task Idempotency_replays_status_headers_and_body_without_execution()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var firstRequest = CreateIdempotentRequest("same-key");
        using var secondRequest = CreateIdempotentRequest("same-key");

        var first = await client.SendAsync(firstRequest);
        var second = await client.SendAsync(secondRequest);
        var firstBytes = await first.Content.ReadAsByteArrayAsync();
        var secondBytes = await second.Content.ReadAsByteArrayAsync();

        second.StatusCode.Should().Be(first.StatusCode).And.Be(HttpStatusCode.Created);
        second.Headers.GetValues("X-Execution").Should().Equal("captured");
        secondBytes.Should().Equal(firstBytes);
        var envelope = await second.Content.ReadFromJsonAsync<ApiResponse<int>>();
        envelope!.Data.Should().Be(1);
    }

    private static HttpRequestMessage CreateIdempotentRequest(string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/test/idempotency")
        {
            Content = JsonContent.Create(new TestRequest("valid"))
        };
        request.Headers.Add("Idempotency-Key", key);
        return request;
    }
}
