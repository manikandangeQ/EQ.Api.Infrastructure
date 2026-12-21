namespace eQ.ApiInfrastructure.Resilience;

/// <summary>Configures an HTTP resilience pipeline.</summary>
public sealed class ResilienceOptions
{
    /// <summary>Gets or sets the number of retry attempts after the original request.</summary>
    public int RetryAttempts { get; set; } = 3;
    /// <summary>Gets or sets the initial exponential retry delay.</summary>
    public TimeSpan RetryBaseDelay { get; set; } = TimeSpan.FromMilliseconds(200);
    /// <summary>Gets or sets the maximum duration allowed for each individual attempt.</summary>
    public TimeSpan AttemptTimeout { get; set; } = TimeSpan.FromSeconds(10);
    /// <summary>Gets or sets the maximum duration for the request including retries.</summary>
    public TimeSpan OverallTimeout { get; set; } = TimeSpan.FromSeconds(30);
    /// <summary>Gets or sets the circuit-breaker sampling window.</summary>
    public TimeSpan CircuitSamplingDuration { get; set; } = TimeSpan.FromSeconds(30);
    /// <summary>Gets or sets how long an open circuit rejects requests.</summary>
    public TimeSpan CircuitBreakDuration { get; set; } = TimeSpan.FromSeconds(30);
    /// <summary>Gets or sets the minimum number of failures needed to open the circuit.</summary>
    public int CircuitMinimumThroughput { get; set; } = 5;
    /// <summary>Gets or sets whether client-level concurrency isolation is enabled.</summary>
    public bool EnableBulkhead { get; set; }
    /// <summary>Gets or sets the maximum number of concurrent requests when the bulkhead is enabled.</summary>
    public int BulkheadPermitLimit { get; set; } = 100;
    /// <summary>Gets or sets the maximum number of queued requests when the bulkhead is enabled.</summary>
    public int BulkheadQueueLimit { get; set; }

    internal void Validate()
    {
        if (RetryAttempts < 0) throw new InvalidOperationException("RetryAttempts cannot be negative.");
        if (RetryBaseDelay <= TimeSpan.Zero) throw new InvalidOperationException("RetryBaseDelay must be positive.");
        if (AttemptTimeout <= TimeSpan.Zero) throw new InvalidOperationException("AttemptTimeout must be positive.");
        if (OverallTimeout <= TimeSpan.Zero) throw new InvalidOperationException("OverallTimeout must be positive.");
        if (OverallTimeout < AttemptTimeout) throw new InvalidOperationException("OverallTimeout must be greater than or equal to AttemptTimeout.");
        if (CircuitSamplingDuration <= TimeSpan.Zero || CircuitBreakDuration <= TimeSpan.Zero) throw new InvalidOperationException("Circuit durations must be positive.");
        if (CircuitMinimumThroughput < 2) throw new InvalidOperationException("CircuitMinimumThroughput must be at least two.");
        if (EnableBulkhead && BulkheadPermitLimit < 1) throw new InvalidOperationException("BulkheadPermitLimit must be positive.");
        if (BulkheadQueueLimit < 0) throw new InvalidOperationException("BulkheadQueueLimit cannot be negative.");
    }
}

