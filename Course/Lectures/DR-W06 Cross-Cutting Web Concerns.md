---
course: Dotnet Refresher
type: lecture
date: 2026-11-30
lecture_no: 6
topic: Cross-Cutting Web Concerns
tags:
  - lecture
trump: T
---
# Week 06 - Cross-Cutting Web Concerns

> [!info] Compile status
> `dotnet` could not be installed in the environment that generated this lesson (network allowlist), so the samples are **not compile-tested**. API names were checked against Microsoft Learn pages. Treat the first build as part of the exercise.

## Concept

In the MVC/Web API days, cross-cutting concerns meant `ExceptionFilterAttribute`, `DelegatingHandler`s, `[Authorize]` filters, `MemoryCache` wrappers and hand-rolled Polly policies. Today each concern is a first-class service plus one middleware line in `Program.cs` (see [[Week 04 - Host, DI, Configuration]] and [[Week 05 - Minimal APIs]]).

**Errors as RFC 9457 ProblemDetails.** Call `AddProblemDetails()`, then `UseExceptionHandler()` and `UseStatusCodePages()`. Every unhandled exception and every empty 4xx/5xx body becomes `application/problem+json`. For mapping exception types to responses, implement `IExceptionHandler` and register it with `AddExceptionHandler<T>()`; return `false` to pass to the next handler. In .NET 10, exceptions that a handler marks as handled are no longer logged by default, so log inside the handler. Also note that `BadHttpRequestException` becomes a 500 unless your handler copies its `StatusCode`.

**Auth.** `AddAuthentication().AddJwtBearer()` reads its settings from the `Authentication:Schemes:Bearer` config section, and `dotnet user-jwts create` mints dev tokens. `MapIdentityApi` gives you cookie/bearer-token endpoints (opaque tokens, not JWTs). .NET 10 adds [passkey support in Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/passkeys) (`SignInManager.PasskeySignInAsync` and friends); the docs show custom endpoints, built into the Blazor Web App template only.

**Rate limiting.** `AddRateLimiter` + `UseRateLimiter` ship in-box with fixed-window, sliding-window, token-bucket and concurrency algorithms. Counters are per instance, not cluster-wide.

**HybridCache.** One abstraction over L1 (in-memory) and optional L2 (`IDistributedCache`, e.g. Redis), with stampede protection and tag invalidation. It replaces the `IMemoryCache` + lock dance.

**Resilience.** `AddStandardResilienceHandler()` on an `HttpClient` adds rate limiter, total timeout, retry, circuit breaker and attempt timeout (Polly v8 underneath) in one call.

```csharp
public sealed class NotFoundHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        if (ex is not KeyNotFoundException) return false;
        ctx.Response.StatusCode = StatusCodes.Status404NotFound;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = ctx,
            Exception = ex,
            ProblemDetails = new() { Status = 404, Title = "Not found", Detail = ex.Message }
        });
    }
}
```

```csharp
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<NotFoundHandler>();
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddAuthorization();
builder.Services.AddHybridCache();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddFixedWindowLimiter("api", w => { w.PermitLimit = 10; w.Window = TimeSpan.FromSeconds(10); });
});
builder.Services.AddHttpClient("upstream", c => c.BaseAddress = new("https://example.org"))
       .AddStandardResilienceHandler();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGet("/items/{id:int}", async (int id, HybridCache cache, CancellationToken ct) =>
    await cache.GetOrCreateAsync($"item-{id}", async c => await LoadAsync(id, c),
        tags: ["items"], cancellationToken: ct))
   .RequireAuthorization()
   .RequireRateLimiting("api");
```

Invalidate with `await cache.RemoveByTagAsync("items");`. Tag invalidation is logical: old values stay until they expire but are treated as misses.

## Then vs now

| Concern | 2020-era way | Now (.NET 10) |
|---|---|---|
| Error payloads | `ExceptionFilterAttribute`, custom JSON shapes | `AddProblemDetails` + `IExceptionHandler` |
| Bearer auth | `AddJwtBearer` with all options coded by hand | `AddJwtBearer()` bound to config, `dotnet user-jwts` for dev |
| Throttling | Third-party (AspNetCoreRateLimit) | Built-in `AddRateLimiter` policies |
| Caching | `IMemoryCache` + locks, separate Redis code | `HybridCache` (L1+L2, stampede-safe, tags) |
| HTTP retries | Hand-built Polly v7 policies via `AddPolicyHandler` | `AddStandardResilienceHandler()` (Polly v8) |

## Exercise

**Goal (30-60 min):** Harden the minimal API from [[Week 05 - Minimal APIs]] (continue that project; if you skipped it, start fresh with the commands below).

```bash
dotnet new web -n TodoApi && cd TodoApi
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
dotnet add package Microsoft.Extensions.Caching.Hybrid
dotnet add package Microsoft.Extensions.Http.Resilience
dotnet user-jwts create --name yanesh
```

Requirements:

- [ ] `AddProblemDetails` + `UseExceptionHandler` + `UseStatusCodePages`; `GET /boom` throws and returns `application/problem+json`.
- [ ] A `NotFoundHandler` (`IExceptionHandler`) maps `KeyNotFoundException` to 404 problem details.
- [ ] `GET /todos/{id}` requires auth; calling without a token gives 401, with the `user-jwts` token gives 200.
- [ ] `GET /todos/{id}` is cached with `HybridCache` under a tag; `POST /todos` calls `RemoveByTagAsync`.
- [ ] A named fixed-window limiter (5 requests / 10 s) returns 429; prove it with a loop of `curl` calls.
- [ ] An `HttpClient` calling a flaky endpoint of your own (`/flaky` fails 2 of 3 times) uses `AddStandardResilienceHandler`; log how many attempts it took.

**Stretch:** Replace the fixed window with a partitioned limiter keyed by authenticated user name (anonymous gets a stricter bucket). Then add Redis as L2 for `HybridCache` and run two instances.

## Self-check

1. What is the difference between `AddProblemDetails()` and `AddExceptionHandler<T>()`, and what does returning `false` from `TryHandleAsync` do?
2. Why might a limit of 100 requests/minute allow 300 across three instances?
3. Is `RemoveByTagAsync` a physical delete? What does that mean for stale values?
4. What strategies does `AddStandardResilienceHandler` include, and what extra care do retries on `POST` need?
5. Where must `UseRateLimiter` sit relative to routing when you use endpoint-specific policies?

### Answers

> [!note]- Answers
> 1. `AddProblemDetails` registers the `IProblemDetailsService`/writers that produce the standard payload; `AddExceptionHandler<T>` registers a custom handler that decides per exception. Returning `false` hands the exception to the next handler or the default behavior.
> 2. Rate-limit counters are in memory per instance, so each instance enforces its own window.
> 3. No. Logical invalidation: entries created before the invalidation are treated as misses and the factory re-runs; old values linger in L1/L2 until they expire.
> 4. Rate limiter, total timeout, retry, circuit breaker, attempt timeout. For non-idempotent methods, disable retries (`options.Retry.DisableForUnsafeHttpMethods()`) or make the operation idempotent.
> 5. After `UseRouting` (implicit with `WebApplication`, so put it after your auth middleware and before the endpoints run); global-only limiters may sit earlier.

## Further reading

- [Handle errors in ASP.NET Core APIs (minimal APIs)](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/handle-errors?view=aspnetcore-10.0)
- [HybridCache library in ASP.NET Core](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid)
- [Build resilient HTTP apps](https://learn.microsoft.com/dotnet/core/resilience/http-resilience)

## Next week

[[Week 07 - Data Access with EF Core 10]]: what changed since EF6, JSON columns, complex types, Dapper, and testing with Testcontainers.
## Raw Notes


## Key Terms
- 

## Questions / Follow-ups
- 

## Related
- [[_Course Home]]