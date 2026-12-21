using System.Security.Cryptography;
using System.Text;
using eQ.ApiInfrastructure.AspNetCore;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace eQ.ApiInfrastructure.Idempotency;

/// <summary>Prevents duplicate execution of keyed unsafe HTTP requests.</summary>
public sealed class IdempotencyMiddleware(
    RequestDelegate next,
    IIdempotencyStore store,
    IOptions<IdempotencyOptions> options,
    IOptions<ApiInfrastructureOptions> apiOptions,
    ILogger<IdempotencyMiddleware> logger)
{
    /// <summary>Processes an HTTP request.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var settings = options.Value;
        if (!IsApplicable(context.Request.Method, settings))
        {
            await next(context);
            return;
        }

        var key = context.Request.Headers[settings.HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key))
        {
            if (settings.RequireKey)
                await WriteErrorAsync(context, 400, new ApiError("idempotency_key_required", $"The {settings.HeaderName} header is required."));
            else
                await next(context);
            return;
        }

        if (context.Request.HasFormContentType || context.Request.ContentType?.StartsWith("multipart/", StringComparison.OrdinalIgnoreCase) == true)
        {
            logger.LogWarning("Skipping idempotency for {Method} {Path} because the request is multipart or form data", context.Request.Method, context.Request.Path);
            await next(context);
            return;
        }

        var bodyHash = await TryHashBodyAsync(context, settings.MaxBodySizeBytes);
        if (bodyHash is null)
        {
            logger.LogWarning("Skipping idempotency for {Method} {Path} because the body exceeds {MaxBodySizeBytes} bytes", context.Request.Method, context.Request.Path, settings.MaxBodySizeBytes);
            await next(context);
            return;
        }

        var fingerprint = Hash($"{context.Request.Method}\n{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}\n{bodyHash}\n{key}");
        var storageKey = $"eq:idempotency:{Hash($"{context.Request.Method}\n{context.Request.PathBase}{context.Request.Path}\n{key}")}";
        var acquisition = await store.AcquireAsync(storageKey, fingerprint, settings.TimeToLive, context.RequestAborted);

        if (acquisition.Status == IdempotencyAcquireStatus.FingerprintMismatch)
        {
            await WriteErrorAsync(context, 409, new ApiError("idempotency_key_reuse", "The idempotency key was already used for a different request."));
            return;
        }

        if (acquisition.Status == IdempotencyAcquireStatus.Completed)
        {
            await ReplayAsync(context, acquisition.Response!);
            return;
        }

        if (acquisition.Status == IdempotencyAcquireStatus.InProgress)
        {
            var completed = await WaitForCompletionAsync(storageKey, fingerprint, settings, context.RequestAborted);
            if (completed is not null) await ReplayAsync(context, completed);
            else await WriteErrorAsync(context, 409, new ApiError("idempotency_in_progress", "An equivalent request is already in progress."));
            return;
        }

        await ExecuteAndStoreAsync(context, storageKey, fingerprint, settings);
    }

    private async Task ExecuteAndStoreAsync(HttpContext context, string storageKey, string fingerprint, IdempotencyOptions settings)
    {
        var originalBody = context.Response.Body;
        await using var capture = new MemoryStream();
        context.Response.Body = capture;
        try
        {
            await next(context);
            var bytes = capture.ToArray();
            if (settings.IsResponseCacheable(context.Response.StatusCode))
            {
                var headers = context.Response.Headers
                    .Where(header => !ExcludedHeaders.Contains(header.Key))
                    .ToDictionary(header => header.Key, header => header.Value.Select(value => value!).ToArray(), StringComparer.OrdinalIgnoreCase);
                var response = new IdempotencyResponse(context.Response.StatusCode, context.Response.ContentType, headers, bytes);
                await store.CompleteAsync(storageKey, fingerprint, response, settings.TimeToLive, context.RequestAborted);
            }
            else
            {
                await store.ReleaseAsync(storageKey, fingerprint, context.RequestAborted);
            }

            capture.Position = 0;
            await capture.CopyToAsync(originalBody, context.RequestAborted);
        }
        catch
        {
            await store.ReleaseAsync(storageKey, fingerprint, CancellationToken.None);
            throw;
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    }

    private async ValueTask<IdempotencyResponse?> WaitForCompletionAsync(string storageKey, string fingerprint, IdempotencyOptions settings, CancellationToken cancellationToken)
    {
        if (settings.InProgressWaitTimeout <= TimeSpan.Zero) return null;
        var deadline = DateTimeOffset.UtcNow + settings.InProgressWaitTimeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(settings.InProgressPollInterval, cancellationToken);
            var completed = await store.GetCompletedAsync(storageKey, fingerprint, cancellationToken);
            if (completed is not null) return completed;
        }
        return null;
    }

    private async Task WriteErrorAsync(HttpContext context, int statusCode, ApiError error)
    {
        var envelope = ApiResponse.FromStatus(statusCode, error).WithMetadata(
            System.Diagnostics.Activity.Current?.Id ?? context.TraceIdentifier,
            context.Request.Headers["X-Correlation-Id"].FirstOrDefault(),
            DateTimeOffset.UtcNow);
        object body = apiOptions.Value.ResponseFormat == ApiResponseFormat.ProblemDetails ? envelope.ToProblemDetails() : envelope;
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(body, ApiJsonSerializerOptions.Create(), context.RequestAborted);
    }

    private static async ValueTask<string?> TryHashBodyAsync(HttpContext context, int maxBytes)
    {
        if (context.Request.ContentLength > maxBytes) return null;
        context.Request.EnableBuffering();
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        var total = 0;
        int read;
        while ((read = await context.Request.Body.ReadAsync(chunk.AsMemory(0, chunk.Length), context.RequestAborted)) > 0)
        {
            total += read;
            if (total > maxBytes)
            {
                context.Request.Body.Position = 0;
                return null;
            }
            await buffer.WriteAsync(chunk.AsMemory(0, read), context.RequestAborted);
        }
        context.Request.Body.Position = 0;
        return Convert.ToHexString(SHA256.HashData(buffer.ToArray()));
    }

    private static bool IsApplicable(string method, IdempotencyOptions settings) =>
        HttpMethods.IsPost(method) || (settings.EnablePut && HttpMethods.IsPut(method)) || (settings.EnablePatch && HttpMethods.IsPatch(method));

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static readonly HashSet<string> ExcludedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        HeaderNames.ContentLength,
        HeaderNames.TransferEncoding,
        HeaderNames.Date
    };

    private static async Task ReplayAsync(HttpContext context, IdempotencyResponse response)
    {
        context.Response.StatusCode = response.StatusCode;
        context.Response.ContentType = response.ContentType;
        foreach (var header in response.Headers) context.Response.Headers[header.Key] = header.Value;
        context.Response.ContentLength = response.Body.Length;
        await context.Response.Body.WriteAsync(response.Body, context.RequestAborted);
    }
}

