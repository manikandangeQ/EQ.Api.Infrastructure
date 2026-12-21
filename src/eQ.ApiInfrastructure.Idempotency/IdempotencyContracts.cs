namespace eQ.ApiInfrastructure.Idempotency;

/// <summary>Describes an attempt to acquire an idempotency record.</summary>
public enum IdempotencyAcquireStatus
{
    /// <summary>The caller acquired ownership and may execute.</summary>
    Acquired,
    /// <summary>An equivalent request is currently executing.</summary>
    InProgress,
    /// <summary>A completed response is available.</summary>
    Completed,
    /// <summary>The key was reused for a different request.</summary>
    FingerprintMismatch
}

/// <summary>Contains the response bytes and metadata needed for exact replay.</summary>
/// <param name="StatusCode">The HTTP status code.</param>
/// <param name="ContentType">The response content type.</param>
/// <param name="Headers">The response headers.</param>
/// <param name="Body">The exact response body.</param>
public sealed record IdempotencyResponse(
    int StatusCode,
    string? ContentType,
    IReadOnlyDictionary<string, string[]> Headers,
    byte[] Body);

/// <summary>Represents an idempotency acquisition result.</summary>
/// <param name="Status">The acquisition status.</param>
/// <param name="Response">The completed response, when available.</param>
public sealed record IdempotencyAcquireResult(IdempotencyAcquireStatus Status, IdempotencyResponse? Response = null);

/// <summary>Defines atomic idempotency storage operations.</summary>
/// <remarks>Multi-instance deployments must provide an implementation whose acquire operation is atomic across instances.</remarks>
public interface IIdempotencyStore
{
    /// <summary>Atomically acquires a key or returns its current state.</summary>
    ValueTask<IdempotencyAcquireResult> AcquireAsync(string storageKey, string fingerprint, TimeSpan timeToLive, CancellationToken cancellationToken);
    /// <summary>Gets a completed response when available.</summary>
    ValueTask<IdempotencyResponse?> GetCompletedAsync(string storageKey, string fingerprint, CancellationToken cancellationToken);
    /// <summary>Marks an acquired request as completed.</summary>
    ValueTask CompleteAsync(string storageKey, string fingerprint, IdempotencyResponse response, TimeSpan timeToLive, CancellationToken cancellationToken);
    /// <summary>Releases an acquired request after a non-cacheable response or failure.</summary>
    ValueTask ReleaseAsync(string storageKey, string fingerprint, CancellationToken cancellationToken);
}

