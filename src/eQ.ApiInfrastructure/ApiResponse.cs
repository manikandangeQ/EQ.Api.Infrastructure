using System.Net;
using System.Text.Json.Serialization;

namespace eQ.ApiInfrastructure;

/// <summary>Represents an API response without a payload.</summary>
public sealed record ApiResponse : IApiResponseEnvelope
{
    /// <summary>Creates an API response instance. Prefer the named factories for application code.</summary>
    [JsonConstructor]
    public ApiResponse(
        bool success,
        int statusCode,
        ApiError? error,
        IReadOnlyList<ApiError>? errors,
        string? traceId = null,
        string? correlationId = null,
        DateTimeOffset timestamp = default)
    {
        Success = success;
        StatusCode = statusCode;
        Error = error;
        Errors = errors;
        TraceId = traceId;
        CorrelationId = correlationId;
        Timestamp = timestamp == default ? DateTimeOffset.UtcNow : timestamp.ToUniversalTime();
    }

    /// <summary>Gets whether the operation succeeded.</summary>
    public bool Success { get; init; }

    /// <summary>Gets the HTTP status code.</summary>
    public int StatusCode { get; init; }

    /// <summary>Gets the primary error.</summary>
    public ApiError? Error { get; init; }

    /// <summary>Gets validation or bulk errors.</summary>
    public IReadOnlyList<ApiError>? Errors { get; init; }

    /// <summary>Gets the distributed trace identifier.</summary>
    public string? TraceId { get; init; }

    /// <summary>Gets the caller-provided correlation identifier.</summary>
    public string? CorrelationId { get; init; }

    /// <summary>Gets the UTC creation time.</summary>
    public DateTimeOffset Timestamp { get; init; }

    /// <inheritdoc />
    public IApiResponseEnvelope WithMetadata(string? traceId, string? correlationId, DateTimeOffset timestamp) =>
        this with { TraceId = traceId, CorrelationId = correlationId, Timestamp = timestamp };

    /// <summary>Creates a response for any valid HTTP status code.</summary>
    public static ApiResponse FromStatus(int statusCode, ApiError? error = null, IReadOnlyList<ApiError>? errors = null)
    {
        ResponseStatusCatalog.Validate(statusCode);
        return new(ResponseStatusCatalog.IsSuccess(statusCode), statusCode, error, errors);
    }

    /// <summary>Creates a 200 response.</summary>
    public static ApiResponse Ok() => FromStatus((int)HttpStatusCode.OK);
    /// <summary>Creates a 201 response.</summary>
    public static ApiResponse Created() => FromStatus((int)HttpStatusCode.Created);
    /// <summary>Creates a 202 response.</summary>
    public static ApiResponse Accepted() => FromStatus((int)HttpStatusCode.Accepted);
    /// <summary>Creates a 204 response.</summary>
    public static ApiResponse NoContent() => FromStatus((int)HttpStatusCode.NoContent);
    /// <summary>Creates a 400 response.</summary>
    public static ApiResponse BadRequest(ApiError error) => FromStatus((int)HttpStatusCode.BadRequest, error);
    /// <summary>Creates a 401 response.</summary>
    public static ApiResponse Unauthorized(ApiError? error = null) => FromStatus((int)HttpStatusCode.Unauthorized, error ?? StandardErrors.Unauthorized);
    /// <summary>Creates a 403 response.</summary>
    public static ApiResponse Forbidden(ApiError? error = null) => FromStatus((int)HttpStatusCode.Forbidden, error ?? StandardErrors.Forbidden);
    /// <summary>Creates a 404 response.</summary>
    public static ApiResponse NotFound(ApiError error) => FromStatus((int)HttpStatusCode.NotFound, error);
    /// <summary>Creates a 409 response.</summary>
    public static ApiResponse Conflict(ApiError error) => FromStatus((int)HttpStatusCode.Conflict, error);
    /// <summary>Creates a 422 response.</summary>
    public static ApiResponse UnprocessableEntity(IReadOnlyList<ApiError> errors) => FromStatus(422, errors: errors);
    /// <summary>Creates a 429 response.</summary>
    public static ApiResponse TooManyRequests(ApiError error) => FromStatus(429, error);
    /// <summary>Creates a 500 response.</summary>
    public static ApiResponse InternalServerError(ApiError? error = null) => FromStatus(500, error ?? StandardErrors.InternalServerError);
    /// <summary>Creates a 502 response.</summary>
    public static ApiResponse BadGateway(ApiError error) => FromStatus(502, error);
    /// <summary>Creates a 503 response.</summary>
    public static ApiResponse ServiceUnavailable(ApiError error) => FromStatus(503, error);
    /// <summary>Creates a 504 response.</summary>
    public static ApiResponse GatewayTimeout(ApiError error) => FromStatus(504, error);
}

/// <summary>Represents an API response containing a payload.</summary>
/// <typeparam name="T">The payload type.</typeparam>
public sealed record ApiResponse<T> : IApiResponseEnvelope
{
    /// <summary>Creates an API response instance. Prefer the named factories for application code.</summary>
    [JsonConstructor]
    public ApiResponse(
        bool success,
        int statusCode,
        T? data,
        ApiError? error,
        IReadOnlyList<ApiError>? errors,
        string? traceId = null,
        string? correlationId = null,
        DateTimeOffset timestamp = default)
    {
        Success = success;
        StatusCode = statusCode;
        Data = data;
        Error = error;
        Errors = errors;
        TraceId = traceId;
        CorrelationId = correlationId;
        Timestamp = timestamp == default ? DateTimeOffset.UtcNow : timestamp.ToUniversalTime();
    }

    /// <summary>Gets whether the operation succeeded.</summary>
    public bool Success { get; init; }
    /// <summary>Gets the HTTP status code.</summary>
    public int StatusCode { get; init; }
    /// <summary>Gets the payload.</summary>
    public T? Data { get; init; }
    /// <summary>Gets the primary error.</summary>
    public ApiError? Error { get; init; }
    /// <summary>Gets validation or bulk errors.</summary>
    public IReadOnlyList<ApiError>? Errors { get; init; }
    /// <summary>Gets the distributed trace identifier.</summary>
    public string? TraceId { get; init; }
    /// <summary>Gets the caller-provided correlation identifier.</summary>
    public string? CorrelationId { get; init; }
    /// <summary>Gets the UTC creation time.</summary>
    public DateTimeOffset Timestamp { get; init; }

    /// <inheritdoc />
    public IApiResponseEnvelope WithMetadata(string? traceId, string? correlationId, DateTimeOffset timestamp) =>
        this with { TraceId = traceId, CorrelationId = correlationId, Timestamp = timestamp };

    /// <summary>Creates a response for any valid HTTP status code.</summary>
    public static ApiResponse<T> FromStatus(int statusCode, T? data = default, ApiError? error = null, IReadOnlyList<ApiError>? errors = null)
    {
        ResponseStatusCatalog.Validate(statusCode);
        return new(ResponseStatusCatalog.IsSuccess(statusCode), statusCode, data, error, errors);
    }

    /// <summary>Creates a 200 response.</summary>
    public static ApiResponse<T> Ok(T data) => FromStatus(200, data);
    /// <summary>Creates a 201 response.</summary>
    public static ApiResponse<T> Created(T data) => FromStatus(201, data);
    /// <summary>Creates a 202 response.</summary>
    public static ApiResponse<T> Accepted(T data) => FromStatus(202, data);
    /// <summary>Creates a 204 response without a payload.</summary>
    public static ApiResponse<T> NoContent() => FromStatus(204);
    /// <summary>Creates a 400 response.</summary>
    public static ApiResponse<T> BadRequest(ApiError error) => FromStatus(400, error: error);
    /// <summary>Creates a 401 response.</summary>
    public static ApiResponse<T> Unauthorized(ApiError? error = null) => FromStatus(401, error: error ?? StandardErrors.Unauthorized);
    /// <summary>Creates a 403 response.</summary>
    public static ApiResponse<T> Forbidden(ApiError? error = null) => FromStatus(403, error: error ?? StandardErrors.Forbidden);
    /// <summary>Creates a 404 response.</summary>
    public static ApiResponse<T> NotFound(ApiError error) => FromStatus(404, error: error);
    /// <summary>Creates a 409 response.</summary>
    public static ApiResponse<T> Conflict(ApiError error) => FromStatus(409, error: error);
    /// <summary>Creates a 422 response.</summary>
    public static ApiResponse<T> UnprocessableEntity(IReadOnlyList<ApiError> errors) => FromStatus(422, errors: errors);
    /// <summary>Creates a 429 response.</summary>
    public static ApiResponse<T> TooManyRequests(ApiError error) => FromStatus(429, error: error);
    /// <summary>Creates a 500 response.</summary>
    public static ApiResponse<T> InternalServerError(ApiError? error = null) => FromStatus(500, error: error ?? StandardErrors.InternalServerError);
    /// <summary>Creates a 502 response.</summary>
    public static ApiResponse<T> BadGateway(ApiError error) => FromStatus(502, error: error);
    /// <summary>Creates a 503 response.</summary>
    public static ApiResponse<T> ServiceUnavailable(ApiError error) => FromStatus(503, error: error);
    /// <summary>Creates a 504 response.</summary>
    public static ApiResponse<T> GatewayTimeout(ApiError error) => FromStatus(504, error: error);
}

/// <summary>Provides common access to generic and non-generic API envelopes.</summary>
public interface IApiResponseEnvelope
{
    /// <summary>Gets whether the operation succeeded.</summary>
    bool Success { get; }
    /// <summary>Gets the HTTP status code.</summary>
    int StatusCode { get; }
    /// <summary>Gets the primary error.</summary>
    ApiError? Error { get; }
    /// <summary>Gets validation or bulk errors.</summary>
    IReadOnlyList<ApiError>? Errors { get; }
    /// <summary>Gets the distributed trace identifier.</summary>
    string? TraceId { get; }
    /// <summary>Gets the correlation identifier.</summary>
    string? CorrelationId { get; }
    /// <summary>Gets the creation time.</summary>
    DateTimeOffset Timestamp { get; }
    /// <summary>Creates an equivalent envelope carrying request metadata.</summary>
    IApiResponseEnvelope WithMetadata(string? traceId, string? correlationId, DateTimeOffset timestamp);
}

internal static class ResponseStatusCatalog
{
    public static bool IsSuccess(int statusCode) => statusCode is >= 200 and <= 299;

    public static void Validate(int statusCode)
    {
        if (statusCode is < 100 or > 599)
        {
            throw new ArgumentOutOfRangeException(nameof(statusCode), statusCode, "An HTTP status code must be between 100 and 599.");
        }
    }
}

internal static class StandardErrors
{
    public static ApiError Unauthorized { get; } = new("unauthorized", "Authentication is required.");
    public static ApiError Forbidden { get; } = new("forbidden", "Access is forbidden.");
    public static ApiError InternalServerError { get; } = new("internal_server_error", "An unexpected error occurred.");
}

