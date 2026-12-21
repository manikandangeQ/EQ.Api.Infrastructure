namespace eQ.ApiInfrastructure.AspNetCore;

/// <summary>Selects the wire representation for errors and responses.</summary>
public enum ApiResponseFormat
{
    /// <summary>Use the stable eQ response envelope.</summary>
    Envelope,
    /// <summary>Use RFC 7807 Problem Details for failed responses.</summary>
    ProblemDetails
}

/// <summary>Configures the shared ASP.NET Core integration.</summary>
public sealed class ApiInfrastructureOptions
{
    /// <summary>Gets or sets the response format. The default is <see cref="ApiResponseFormat.Envelope"/>.</summary>
    public ApiResponseFormat ResponseFormat { get; set; } = ApiResponseFormat.Envelope;
}

