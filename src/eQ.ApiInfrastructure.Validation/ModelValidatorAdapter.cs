using FluentValidation;

namespace eQ.ApiInfrastructure.Validation;

/// <summary>Adapts one or more validators for a model type to the non-generic validation filter.</summary>
public interface IModelValidatorAdapter
{
    /// <summary>Determines whether this adapter validates the supplied runtime type.</summary>
    bool CanValidate(Type type);
    /// <summary>Validates a model and returns API errors.</summary>
    ValueTask<IReadOnlyList<ApiError>> ValidateAsync(object model, CancellationToken cancellationToken);
}

/// <summary>Adapts all registered FluentValidation validators for <typeparamref name="T"/>.</summary>
/// <typeparam name="T">The validated model type.</typeparam>
public sealed class ModelValidatorAdapter<T>(IEnumerable<IValidator<T>> validators) : IModelValidatorAdapter
{
    /// <inheritdoc />
    public bool CanValidate(Type type) => typeof(T).IsAssignableFrom(type);

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<ApiError>> ValidateAsync(object model, CancellationToken cancellationToken)
    {
        var errors = new List<ApiError>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync((T)model, cancellationToken);
            errors.AddRange(result.Errors.Select(failure => new ApiError(
                string.IsNullOrWhiteSpace(failure.ErrorCode) ? "validation_failed" : failure.ErrorCode,
                failure.ErrorMessage,
                failure.PropertyName)));
        }

        return errors;
    }
}

