namespace eQ.ApiInfrastructure;

/// <summary>Describes an error exposed by an API response.</summary>
/// <param name="Code">The stable machine-readable error code.</param>
/// <param name="Message">The human-readable error message.</param>
/// <param name="Field">The optional field or property path.</param>
/// <param name="Details">Optional structured diagnostic details.</param>
public sealed record ApiError(
    string Code,
    string Message,
    string? Field = null,
    IReadOnlyDictionary<string, object?>? Details = null)
{
    /// <summary>Converts this API error to a framework-agnostic error.</summary>
    /// <returns>An equivalent <see cref="Error"/>.</returns>
    public Error ToError() => new(Code, Message, Field, Details);
}

