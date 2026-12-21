using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace eQ.ApiInfrastructure.Tests;

public sealed class CoreTests
{
    public static TheoryData<ApiResponse, int, bool> Responses => new()
    {
        { ApiResponse.Ok(), 200, true }, { ApiResponse.Created(), 201, true },
        { ApiResponse.Accepted(), 202, true }, { ApiResponse.NoContent(), 204, true },
        { ApiResponse.BadRequest(new("bad", "bad")), 400, false },
        { ApiResponse.Unauthorized(), 401, false }, { ApiResponse.Forbidden(), 403, false },
        { ApiResponse.NotFound(new("missing", "missing")), 404, false },
        { ApiResponse.Conflict(new("conflict", "conflict")), 409, false },
        { ApiResponse.UnprocessableEntity([new("invalid", "invalid")]), 422, false },
        { ApiResponse.TooManyRequests(new("limited", "limited")), 429, false },
        { ApiResponse.InternalServerError(), 500, false },
        { ApiResponse.BadGateway(new("gateway", "gateway")), 502, false },
        { ApiResponse.ServiceUnavailable(new("unavailable", "unavailable")), 503, false },
        { ApiResponse.GatewayTimeout(new("timeout", "timeout")), 504, false }
    };

    [Theory]
    [MemberData(nameof(Responses))]
    public void Factory_sets_status_and_success(ApiResponse response, int status, bool success)
    {
        response.StatusCode.Should().Be(status);
        response.Success.Should().Be(success);
    }

    [Fact]
    public void Serializer_uses_stable_contract()
    {
        var json = JsonSerializer.Serialize(ApiResponse<string>.Ok("value"), ApiJsonSerializerOptions.Create());
        json.Should().Contain("\"success\":true").And.Contain("\"statusCode\":200").And.NotContain("\"error\"");
    }

    [Fact]
    public async Task Result_composes_success_and_failure()
    {
        Result<int> result = 2;
        var mapped = result.Map(value => value * 2).Ensure(value => value == 4, new("wrong", "wrong"));
        var bound = await mapped.BindAsync((value, _) => ValueTask.FromResult<Result<string>>(value.ToString()));
        var tapped = string.Empty;
        bound.Tap(value => tapped = value);
        bound.IsSuccess.Should().BeTrue();
        bound.Value.Should().Be("4");
        tapped.Should().Be("4");
        bound.Match(value => value, error => error.Code).Should().Be("4");

        Result<int> failed = new Error("failed", "failed");
        failed.Map(value => value + 1).Error!.Code.Should().Be("failed");
        Action read = () => _ = failed.Value;
        read.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Generic_factories_cover_the_status_catalog()
    {
        var error = new ApiError("code", "message");
        var cases = new IApiResponseEnvelope[]
        {
            ApiResponse<int>.Ok(1), ApiResponse<int>.Created(1), ApiResponse<int>.Accepted(1), ApiResponse<int>.NoContent(),
            ApiResponse<int>.BadRequest(error), ApiResponse<int>.Unauthorized(), ApiResponse<int>.Forbidden(),
            ApiResponse<int>.NotFound(error), ApiResponse<int>.Conflict(error),
            ApiResponse<int>.UnprocessableEntity([error]), ApiResponse<int>.TooManyRequests(error),
            ApiResponse<int>.InternalServerError(), ApiResponse<int>.BadGateway(error),
            ApiResponse<int>.ServiceUnavailable(error), ApiResponse<int>.GatewayTimeout(error)
        };
        cases.Select(response => response.StatusCode).Should().Equal(200, 201, 202, 204, 400, 401, 403, 404, 409, 422, 429, 500, 502, 503, 504);
        cases.Where(response => response.StatusCode < 300).Should().OnlyContain(response => response.Success);
        cases.Where(response => response.StatusCode >= 400).Should().OnlyContain(response => !response.Success);
    }

    [Fact]
    public void Responses_validate_status_and_copy_metadata()
    {
        Action belowRange = () => ApiResponse.FromStatus(99);
        Action aboveRange = () => ApiResponse<int>.FromStatus(600);
        belowRange.Should().Throw<ArgumentOutOfRangeException>();
        aboveRange.Should().Throw<ArgumentOutOfRangeException>();

        var timestamp = DateTimeOffset.Parse("2026-11-20T10:00:00Z");
        var response = ApiResponse.Ok().WithMetadata("trace", "correlation", timestamp);
        response.TraceId.Should().Be("trace");
        response.CorrelationId.Should().Be("correlation");
        response.Timestamp.Should().Be(timestamp);
        var generic = ApiResponse<int>.Ok(1).WithMetadata("generic-trace", "generic-correlation", timestamp);
        generic.TraceId.Should().Be("generic-trace");
    }

    [Fact]
    public void Errors_convert_in_both_directions()
    {
        var details = new Dictionary<string, object?> { ["limit"] = 3 };
        var error = new Error("code", "message", "field", details);
        var apiError = error.ToApiError();
        apiError.ToError().Should().Be(error);
    }

    [Fact]
    public async Task Non_generic_result_composes_all_paths()
    {
        var tapped = false;
        var success = Result.Success().Tap(() => tapped = true);
        tapped.Should().BeTrue();
        success.IsFailure.Should().BeFalse();
        success.Map(() => 4).Value.Should().Be(4);
        success.Bind(Result.Success).IsSuccess.Should().BeTrue();
        success.Ensure(() => false, new("ensure", "failed")).Error!.Code.Should().Be("ensure");
        success.Match(() => "yes", error => error.Code).Should().Be("yes");
        (await success.MapAsync(_ => ValueTask.FromResult(5))).Value.Should().Be(5);
        (await success.BindAsync(_ => ValueTask.FromResult(Result.Success()))).IsSuccess.Should().BeTrue();

        var failure = Result.Failure(new("failed", "failed"));
        failure.IsFailure.Should().BeTrue();
        failure.Tap(() => throw new InvalidOperationException()).Should().BeSameAs(failure);
        failure.Map(() => 1).Error!.Code.Should().Be("failed");
        failure.Bind(Result.Success).Should().BeSameAs(failure);
        failure.Ensure(() => true, new("unused", "unused")).Should().BeSameAs(failure);
        failure.Match(() => "success", error => error.Code).Should().Be("failed");
        (await failure.MapAsync<int>(_ => ValueTask.FromResult(1))).Error!.Code.Should().Be("failed");
        (await failure.BindAsync(_ => ValueTask.FromResult(Result.Success()))).Should().BeSameAs(failure);
    }

    [Fact]
    public async Task Generic_result_exercises_async_and_failed_paths()
    {
        Result<int> success = 2;
        success.IsFailure.Should().BeFalse();
        success.Bind(value => Result<string>.Success(value.ToString())).Value.Should().Be("2");
        (await success.MapAsync((value, _) => ValueTask.FromResult(value * 3))).Value.Should().Be(6);
        success.Ensure(value => value > 10, new("small", "small")).Error!.Code.Should().Be("small");

        Result<int> failure = new Error("failed", "failed");
        failure.IsFailure.Should().BeTrue();
        failure.Bind(value => Result<string>.Success(value.ToString())).Error!.Code.Should().Be("failed");
        (await failure.MapAsync((value, _) => ValueTask.FromResult(value * 3))).Error!.Code.Should().Be("failed");
        (await failure.BindAsync((value, _) => ValueTask.FromResult<Result<string>>(value.ToString()))).Error!.Code.Should().Be("failed");
        failure.Tap(_ => throw new InvalidOperationException()).Should().BeSameAs(failure);
        failure.Ensure(_ => false, new("other", "other")).Should().BeSameAs(failure);
        failure.Match(value => value.ToString(), error => error.Code).Should().Be("failed");
    }

    [Fact]
    public void Result_rejects_null_success_values()
    {
        Action create = () => Result<string>.Success(null!);
        create.Should().Throw<ArgumentNullException>();
    }
}

