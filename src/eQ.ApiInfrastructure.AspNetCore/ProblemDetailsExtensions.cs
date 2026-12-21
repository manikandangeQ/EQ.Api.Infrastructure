using Microsoft.AspNetCore.Mvc;

namespace eQ.ApiInfrastructure.AspNetCore;

/// <summary>Converts between eQ envelopes and RFC 7807 Problem Details.</summary>
public static class ProblemDetailsExtensions
{
    /// <summary>Converts a failed envelope to Problem Details.</summary>
    public static ProblemDetails ToProblemDetails(this IApiResponseEnvelope response)
    {
        ArgumentNullException.ThrowIfNull(response);
        var primary = response.Error ?? response.Errors?.FirstOrDefault();
        var problem = new ProblemDetails
        {
            Status = response.StatusCode,
            Title = primary?.Code ?? "request_failed",
            Detail = primary?.Message,
            Type = $"urn:eq:error:{primary?.Code ?? "request_failed"}"
        };
        problem.Extensions["success"] = false;
        problem.Extensions["traceId"] = response.TraceId;
        problem.Extensions["correlationId"] = response.CorrelationId;
        problem.Extensions["timestamp"] = response.Timestamp;
        if (response.Error is not null) problem.Extensions["error"] = response.Error;
        if (response.Errors is not null) problem.Extensions["errors"] = response.Errors;
        return problem;
    }

    /// <summary>Converts Problem Details to a non-generic envelope.</summary>
    public static ApiResponse ToApiResponse(this ProblemDetails problem)
    {
        ArgumentNullException.ThrowIfNull(problem);
        var status = problem.Status ?? 500;
        var code = problem.Title ?? "request_failed";
        var error = new ApiError(code, problem.Detail ?? "The request failed.");
        return ApiResponse.FromStatus(status, error);
    }
}

