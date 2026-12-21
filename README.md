# eQ.ApiInfrastructure

Production-oriented API infrastructure building blocks for controller-based .NET 10 microservices. The packages are intentionally split so a domain library can use `Result<T>` without receiving ASP.NET Core, FluentValidation, caching, or Polly dependencies.

> Requires .NET 10. This v1 package line does not support .NET 8 or .NET 9. Supporting an older runtime later will use a separate compatibility line; dropping `net10.0` for a future runtime is a major-version change.

## Install

```shell
dotnet add package eQ.ApiInfrastructure
dotnet add package eQ.ApiInfrastructure.AspNetCore
dotnet add package eQ.ApiInfrastructure.Validation
dotnet add package eQ.ApiInfrastructure.Idempotency
dotnet add package eQ.ApiInfrastructure.Resilience
```

Install only the capabilities the service uses.

## Core responses and Result

```csharp
Result<Order> result = await service.CreateAsync(request, cancellationToken);
return result.ToActionResult(successStatusCode: StatusCodes.Status201Created);
```

`Result` and `Result<T>` are sealed classes rather than structs so their default value cannot create an invalid success state and generic payloads do not incur struct boxing or null-state ambiguity. Composition uses the conventional `Map`, `Bind`, `Match`, `Tap`, and `Ensure` names.

## ASP.NET Core setup

```csharp
using eQ.ApiInfrastructure.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddApiInfrastructure(options =>
    options.ResponseFormat = ApiResponseFormat.Envelope);
var app = builder.Build();
app.MapControllers();
app.Run();
```

To format framework-generated authorization failures, opt in explicitly:

```csharp
builder.Services
    .AddApiInfrastructure()
    .AddApiInfrastructureAuthenticationEnvelope();
```

This is off by default and does not silently replace .NET 10 authentication behavior.

## Validation

```csharp
using eQ.ApiInfrastructure.AspNetCore;
using eQ.ApiInfrastructure.Validation;

builder.Services.AddControllers();
builder.Services
    .AddApiInfrastructure()
    .AddValidatorsFromAssemblyContaining<Program>();
```

Validation runs all registered FluentValidation validators, including asynchronous rules, and returns 422 by default. Configure `FailureStatusCode` when registering if a service requires another status. Apply `[SkipValidation]` to a controller or action to bypass it. The registration suppresses `[ApiController]`'s automatic model-state response so errors remain in the selected contract.

## Idempotency

```csharp
using eQ.ApiInfrastructure.Idempotency;

builder.Services.AddDistributedMemoryCache();
builder.Services.AddApiInfrastructure()
    .AddApiInfrastructureIdempotency(options =>
        options.TimeToLive = TimeSpan.FromHours(24));
var app = builder.Build();
app.UseApiInfrastructureIdempotency();
```

In production, configure `AddStackExchangeRedisCache` or another `IDistributedCache`. The supplied store uses a process-local atomic gate because `IDistributedCache` has no compare-and-set operation. A multi-instance deployment requiring strict duplicate exclusion must replace `IIdempotencyStore` with an atomic distributed implementation.

| Situation | Behavior |
|---|---|
| POST with no key, `RequireKey=false` | Execute normally; do not cache |
| Applicable method with no key, `RequireKey=true` | Return 400 `idempotency_key_required` |
| First keyed request | Acquire, execute, and cache a terminal 2xx–4xx response |
| Same key and fingerprint after completion | Replay status, headers, and body bytes without executing |
| Same key with another request fingerprint | Return 409 `idempotency_key_reuse` |
| Same request while first execution is running | Return 409 `idempotency_in_progress`, or wait for the configured interval |
| 5xx response or exception | Release the acquisition; do not cache |
| Body larger than 64 KB | Skip with a structured warning |
| Multipart/form-data or streaming-style request | Skip with a structured warning |
| GET or DELETE | Always skip |
| PUT or PATCH | Skip unless explicitly enabled |

Place the middleware after correlation/error handling and before endpoint execution.

## Resilient HTTP clients

Simple typed client:

```csharp
using eQ.ApiInfrastructure.Resilience;

builder.Services
    .AddApiInfrastructure()
    .AddResilientHttpClient<CatalogClient>();
```

With a base address:

```csharp
builder.Services
    .AddApiInfrastructure()
    .AddResilientHttpClient<CatalogClient>(
        new Uri(builder.Configuration["Catalog:BaseUrl"]!));
```

With a customized primary handler:

```csharp
builder.Services
    .AddApiInfrastructure()
    .AddResilientHttpClient<CatalogClient>(
        services => new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        });
```

Defaults are three exponential retries with jitter, a five-failure circuit threshold in a 30-second window, a 30-second break, a 10-second per-attempt timeout, and a 30-second overall timeout. The optional concurrency limiter is disabled. A valid `Retry-After` header controls the 429 delay. Telemetry comes from Polly's built-in `System.Diagnostics.Metrics` instrumentation.

## Stable JSON contract

Properties are camel-cased, nulls are omitted, enums are strings, and timestamps are UTC ISO-8601 values. Trace and correlation fields appear when available.

### 200

```json
{"success":true,"statusCode":200,"data":{"id":"42"},"traceId":"00-abcd","correlationId":"request-7","timestamp":"2026-11-20T10:00:00+00:00"}
```

### 201

```json
{"success":true,"statusCode":201,"data":{"id":"42"},"traceId":"00-abcd","timestamp":"2026-11-20T10:00:00+00:00"}
```

### 400

```json
{"success":false,"statusCode":400,"error":{"code":"bad_request","message":"The request is invalid."},"traceId":"00-abcd","timestamp":"2026-11-20T10:00:00+00:00"}
```

### 404

```json
{"success":false,"statusCode":404,"error":{"code":"not_found","message":"The resource was not found."},"traceId":"00-abcd","timestamp":"2026-11-20T10:00:00+00:00"}
```

### 422

```json
{"success":false,"statusCode":422,"errors":[{"code":"NotEmptyValidator","message":"Name is required.","field":"Name"}],"traceId":"00-abcd","timestamp":"2026-11-20T10:00:00+00:00"}
```

### 500

```json
{"success":false,"statusCode":500,"error":{"code":"internal_server_error","message":"An unexpected error occurred."},"traceId":"00-abcd","timestamp":"2026-11-20T10:00:00+00:00"}
```

Set `ApiInfrastructureOptions.ResponseFormat` to `ProblemDetails` to emit RFC 7807 for failures. Successes continue using the envelope. `ProblemDetails` extensions preserve error and request metadata.

## .NET 10 notes

- `WithOpenApi()` is not used; this library owns response infrastructure, not OpenAPI decoration.
- Known API endpoints no longer receive cookie redirects; the optional authentication-envelope handler formats their 401/403 responses.
- `IActionContextAccessor` is not used; filters receive `HttpContext` directly.
- An `IExceptionHandler` returning `true` suppresses diagnostics in .NET 10; this package intentionally does not install a global exception handler.
- Built-in `System.Linq.AsyncEnumerable` is used where needed; the obsolete `System.Linq.Async` package is not referenced.
- EF Core is not referenced. Database-backed idempotency belongs in a consumer implementation of `IIdempotencyStore`.
- OpenAPI 3.1.1 assumptions are avoided because this package exposes no OpenAPI surface.

ASP.NET Core has no request synchronization context, so `ConfigureAwait(false)` adds noise without improving request execution and is not used in ASP.NET Core code.

## Breaking-change policy

Minor versions preserve package IDs, public namespaces, public interfaces, Result invariants, standard error codes, default observable behavior, and the JSON field contract. Minor versions may add factories, overloads, optional settings, or non-breaking strategy choices.

Removing or renaming public members, changing existing JSON fields, changing default semantics, changing package/namespace identity, or dropping `net10.0` in favor of `net11.0` requires a new major version.

## Build and release

```shell
dotnet restore eQ.ApiInfrastructure.slnx
dotnet build eQ.ApiInfrastructure.slnx -c Release --no-restore
dotnet test eQ.ApiInfrastructure.slnx -c Release --no-build --collect:"XPlat Code Coverage"
dotnet pack eQ.ApiInfrastructure.slnx -c Release --no-build -o artifacts/packages
```

Nerdbank.GitVersioning reads `version.json`. Push a `v*` tag to run the NuGet publication workflow. Set the repository secret `NUGET_API_KEY` first.

