using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace eQ.ApiInfrastructure.AspNetCore;

/// <summary>Enriches API envelopes and applies the configured error representation.</summary>
public sealed class ApiResponseResultFilter(IOptions<ApiInfrastructureOptions> options) : IAsyncResultFilter
{
    /// <inheritdoc />
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ObjectResult { Value: IApiResponseEnvelope envelope } objectResult)
        {
            var enriched = envelope.WithMetadata(
                Activity.Current?.Id ?? context.HttpContext.TraceIdentifier,
                context.HttpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault(),
                DateTimeOffset.UtcNow);

            objectResult.StatusCode = enriched.StatusCode;
            objectResult.Value = options.Value.ResponseFormat == ApiResponseFormat.ProblemDetails && !enriched.Success
                ? enriched.ToProblemDetails()
                : enriched;
        }

        await next();
    }
}

