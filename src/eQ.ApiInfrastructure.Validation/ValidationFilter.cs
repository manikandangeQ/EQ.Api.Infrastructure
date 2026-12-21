using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace eQ.ApiInfrastructure.Validation;

/// <summary>Runs registered validators against incoming controller action arguments.</summary>
public sealed class ValidationFilter(
    IEnumerable<IModelValidatorAdapter> adapters,
    IOptions<ValidationOptions> options) : IAsyncActionFilter
{
    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.ActionDescriptor.EndpointMetadata.OfType<SkipValidationAttribute>().Any())
        {
            await next();
            return;
        }

        var errors = new List<ApiError>();
        foreach (var entry in context.ModelState.Where(entry => entry.Value?.Errors.Count > 0))
        {
            errors.AddRange(entry.Value!.Errors.Select(error => new ApiError(
                "validation_failed",
                error.ErrorMessage.Length > 0 ? error.ErrorMessage : error.Exception?.Message ?? "The value is invalid.",
                entry.Key)));
        }

        foreach (var argument in context.ActionArguments.Values.Where(value => value is not null))
        {
            foreach (var adapter in adapters.Where(candidate => candidate.CanValidate(argument!.GetType())))
            {
                errors.AddRange(await adapter.ValidateAsync(argument!, context.HttpContext.RequestAborted));
            }
        }

        if (errors.Count == 0)
        {
            await next();
            return;
        }

        var status = options.Value.FailureStatusCode;
        context.Result = new ObjectResult(ApiResponse.FromStatus(status, errors: errors)) { StatusCode = status };
    }
}

