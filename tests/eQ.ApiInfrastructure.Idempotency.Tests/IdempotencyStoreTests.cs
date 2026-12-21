using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQ.ApiInfrastructure.Idempotency.Tests;

public sealed class IdempotencyStoreTests
{
    [Fact]
    public async Task Store_acquires_blocks_and_replays()
    {
        var provider = new ServiceCollection().AddDistributedMemoryCache().BuildServiceProvider();
        var store = new DistributedCacheIdempotencyStore(provider.GetRequiredService<IDistributedCache>());
        var ttl = TimeSpan.FromMinutes(1);
        (await store.AcquireAsync("key", "fingerprint", ttl, default)).Status.Should().Be(IdempotencyAcquireStatus.Acquired);
        (await store.AcquireAsync("key", "fingerprint", ttl, default)).Status.Should().Be(IdempotencyAcquireStatus.InProgress);
        (await store.AcquireAsync("key", "other", ttl, default)).Status.Should().Be(IdempotencyAcquireStatus.FingerprintMismatch);
        var response = new IdempotencyResponse(201, "application/json", new Dictionary<string, string[]>(), [1, 2, 3]);
        await store.CompleteAsync("key", "fingerprint", response, ttl, default);
        var replay = await store.AcquireAsync("key", "fingerprint", ttl, default);
        replay.Status.Should().Be(IdempotencyAcquireStatus.Completed);
        replay.Response!.Body.Should().Equal(1, 2, 3);
    }
}

