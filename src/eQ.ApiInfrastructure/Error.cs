namespace eQ.ApiInfrastructure;

/// <summary>Describes a framework-agnostic application error.</summary>
/// <param name="Code">The stable machine-readable error code.</param>
/// <param name="Message">The human-readable error message.</param>
/// <param name="Field">The optional field or property path.</param>
/// <param name="Details">Optional structured diagnostic details.</param>
public sealed record Error(
    string Code,
    string Message,
    string? Field = null,
    IReadOnlyDictionary<string, object?>? Details = null)
{
    /// <summary>Converts this error to its API representation.</summary>
    /// <returns>An equivalent <see cref="ApiError"/>.</returns>
    public ApiError ToApiError() => new(Code, Message, Field, Details);
}

