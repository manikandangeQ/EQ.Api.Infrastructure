namespace eQ.ApiInfrastructure.Idempotency;

/// <summary>Configures idempotent request processing.</summary>
public sealed class IdempotencyOptions
{
    /// <summary>Gets or sets the request header carrying the idempotency key.</summary>
    public string HeaderName { get; set; } = "Idempotency-Key";
    /// <summary>Gets or sets whether applicable requests must provide a key.</summary>
    public bool RequireKey { get; set; }
    /// <summary>Gets or sets whether PUT requests participate.</summary>
    public bool EnablePut { get; set; }
    /// <summary>Gets or sets whether PATCH requests participate.</summary>
    public bool EnablePatch { get; set; }
    /// <summary>Gets or sets how long completed records remain available.</summary>
    public TimeSpan TimeToLive { get; set; } = TimeSpan.FromHours(24);
    /// <summary>Gets or sets the largest request body that will be fingerprinted.</summary>
    public int MaxBodySizeBytes { get; set; } = 64 * 1024;
    /// <summary>Gets or sets how long an in-progress duplicate waits before receiving a conflict. Zero disables waiting.</summary>
    public TimeSpan InProgressWaitTimeout { get; set; } = TimeSpan.Zero;
    /// <summary>Gets or sets the polling interval used while waiting for completion.</summary>
    public TimeSpan InProgressPollInterval { get; set; } = TimeSpan.FromMilliseconds(50);
    /// <summary>Gets or sets the predicate deciding which response status codes are cached.</summary>
    public Func<int, bool> IsResponseCacheable { get; set; } = statusCode => statusCode is >= 200 and <= 499;
}

