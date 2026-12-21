using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace eQ.ApiInfrastructure.AspNetCore.Tests;

public sealed class AspNetCoreTests
{
    [Fact]
    public void Envelope_converts_to_problem_details_and_back()
    {
        var response = ApiResponse.NotFound(new("not_found", "Missing")) with { TraceId = "trace" };
        var problem = response.ToProblemDetails();
        problem.Status.Should().Be(404);
        problem.Extensions["traceId"].Should().Be("trace");
        problem.ToApiResponse().Error!.Code.Should().Be("not_found");
    }

    [Fact]
    public void Result_converts_to_typed_object_result()
    {
        Result<string> result = "created";
        var action = result.ToActionResult(201).Should().BeOfType<ObjectResult>().Subject;
        action.StatusCode.Should().Be(201);
        action.Value.Should().BeOfType<ApiResponse<string>>().Which.Data.Should().Be("created");
    }

    [Fact]
    public void No_content_returns_status_result() =>
        ApiResponse.NoContent().ToActionResult().Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(204);
}

