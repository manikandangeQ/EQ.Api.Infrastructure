using Microsoft.AspNetCore.Mvc;

namespace eQ.ApiInfrastructure.AspNetCore;

/// <summary>Converts envelopes and Results to MVC action results.</summary>
public static class ActionResultExtensions
{
    /// <summary>Converts a response envelope to an action result.</summary>
    public static IActionResult ToActionResult(this ApiResponse response) =>
        response.StatusCode == 204 ? new StatusCodeResult(204) : new ObjectResult(response) { StatusCode = response.StatusCode };

    /// <summary>Converts a generic response envelope to an action result.</summary>
    public static IActionResult ToActionResult<T>(this ApiResponse<T> response) =>
        new ObjectResult(response) { StatusCode = response.StatusCode };

    /// <summary>Converts a Result to an enveloped action result.</summary>
    public static IActionResult ToActionResult<T>(this Result<T> result, int successStatusCode = 200, IErrorStatusCodeMapper? mapper = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.IsSuccess)
        {
            return ApiResponse<T>.FromStatus(successStatusCode, result.Value).ToActionResult();
        }

        var status = (mapper ?? DefaultErrorStatusCodeMapper.Instance).Map(result.Error!);
        return ApiResponse<T>.FromStatus(status, error: result.Error!.ToApiError()).ToActionResult();
    }
}

/// <summary>Maps domain errors to HTTP status codes.</summary>
public interface IErrorStatusCodeMapper
{
    /// <summary>Maps an error to an HTTP status code.</summary>
    int Map(Error error);
}

/// <summary>Provides the default error-code to HTTP-status mapping.</summary>
public sealed class DefaultErrorStatusCodeMapper : IErrorStatusCodeMapper
{
    internal static DefaultErrorStatusCodeMapper Instance { get; } = new();

    /// <inheritdoc />
    public int Map(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return error.Code switch
        {
            "validation_failed" => 422,
            "unauthorized" => 401,
            "forbidden" => 403,
            "not_found" => 404,
            "conflict" => 409,
            "too_many_requests" => 429,
            _ => 500
        };
    }
}

