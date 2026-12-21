using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace eQ.ApiInfrastructure.AspNetCore;

internal sealed class ApiAuthorizationMiddlewareResultHandler(IOptions<ApiInfrastructureOptions> options) : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _fallback = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (!authorizeResult.Challenged && !authorizeResult.Forbidden)
        {
            await _fallback.HandleAsync(next, context, policy, authorizeResult);
            return;
        }

        var response = authorizeResult.Challenged ? ApiResponse.Unauthorized() : ApiResponse.Forbidden();
        var enriched = response.WithMetadata(
            Activity.Current?.Id ?? context.TraceIdentifier,
            context.Request.Headers["X-Correlation-Id"].FirstOrDefault(),
            DateTimeOffset.UtcNow);
        context.Response.StatusCode = enriched.StatusCode;
        object body = options.Value.ResponseFormat == ApiResponseFormat.ProblemDetails ? enriched.ToProblemDetails() : enriched;
        await context.Response.WriteAsJsonAsync(body, ApiJsonSerializerOptions.Create(), context.RequestAborted);
    }
}
