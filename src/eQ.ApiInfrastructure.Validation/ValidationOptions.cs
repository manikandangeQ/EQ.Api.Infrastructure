namespace eQ.ApiInfrastructure.Validation;

/// <summary>Configures automatic request-model validation.</summary>
public sealed class ValidationOptions
{
    /// <summary>Gets or sets the HTTP status returned for validation failures. The default is 422.</summary>
    public int FailureStatusCode { get; set; } = 422;
}

