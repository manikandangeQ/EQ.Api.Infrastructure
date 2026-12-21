using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace eQ.ApiInfrastructure.Idempotency;

/// <summary>Stores idempotency records in <see cref="IDistributedCache"/> with process-local atomic acquisition.</summary>
/// <remarks>The cache abstraction has no compare-and-set primitive. Supply a distributed atomic implementation for strict cross-instance exclusion.</remarks>
public sealed class DistributedCacheIdempotencyStore(IDistributedCache cache) : IIdempotencyStore
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _gates = new(StringComparer.Ordinal);
    private readonly JsonSerializerOptions _serializerOptions = ApiJsonSerializerOptions.Create();

    /// <inheritdoc />
    public async ValueTask<IdempotencyAcquireResult> AcquireAsync(string storageKey, string fingerprint, TimeSpan timeToLive, CancellationToken cancellationToken)
    {
        var gate = _gates.GetOrAdd(storageKey, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            var existing = await ReadAsync(storageKey, cancellationToken);
            if (existing is not null)
            {
                if (!string.Equals(existing.Fingerprint, fingerprint, StringComparison.Ordinal))
                    return new(IdempotencyAcquireStatus.FingerprintMismatch);
                return existing.Response is null
                    ? new(IdempotencyAcquireStatus.InProgress)
                    : new(IdempotencyAcquireStatus.Completed, existing.Response);
            }

            await WriteAsync(storageKey, new CacheEntry(fingerprint, null), timeToLive, cancellationToken);
            return new(IdempotencyAcquireStatus.Acquired);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask<IdempotencyResponse?> GetCompletedAsync(string storageKey, string fingerprint, CancellationToken cancellationToken)
    {
        var entry = await ReadAsync(storageKey, cancellationToken);
        return entry is not null && string.Equals(entry.Fingerprint, fingerprint, StringComparison.Ordinal) ? entry.Response : null;
    }

    /// <inheritdoc />
    public async ValueTask CompleteAsync(string storageKey, string fingerprint, IdempotencyResponse response, TimeSpan timeToLive, CancellationToken cancellationToken)
    {
        await WriteAsync(storageKey, new CacheEntry(fingerprint, response), timeToLive, cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask ReleaseAsync(string storageKey, string fingerprint, CancellationToken cancellationToken)
    {
        var gate = _gates.GetOrAdd(storageKey, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            var entry = await ReadAsync(storageKey, cancellationToken);
            if (entry is { Response: null } && string.Equals(entry.Fingerprint, fingerprint, StringComparison.Ordinal))
                await cache.RemoveAsync(storageKey, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private async ValueTask<CacheEntry?> ReadAsync(string key, CancellationToken cancellationToken)
    {
        var bytes = await cache.GetAsync(key, cancellationToken);
        return bytes is null ? null : JsonSerializer.Deserialize<CacheEntry>(bytes, _serializerOptions);
    }

    private Task WriteAsync(string key, CacheEntry entry, TimeSpan ttl, CancellationToken cancellationToken) =>
        cache.SetAsync(
            key,
            JsonSerializer.SerializeToUtf8Bytes(entry, _serializerOptions),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl },
            cancellationToken);

    private sealed record CacheEntry(string Fingerprint, IdempotencyResponse? Response);
}

