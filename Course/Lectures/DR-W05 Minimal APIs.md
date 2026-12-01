---
course: Dotnet Refresher
type: lecture
date: 2026-11-07
lecture_no: 5
topic: Minimal APIs
tags:
  - lecture
trump: T
---
# Week 05 - Minimal APIs

> Note: no .NET SDK was available in the run environment, so the samples below were **not compile-tested**. APIs were checked against current Microsoft docs and articles; if anything fails to build, trust the compiler error and the docs over this page.

## Concept

Last week ([[Week 04 - Generic Host and Dependency Injection]]) you replaced `Startup.cs` with a single `Program.cs`. Minimal APIs are the next step: they replace the ApiController/attribute-routing/`IActionResult` ceremony of Web API 2 and MVC controllers with plain lambdas or methods mapped straight onto routes. Controllers still exist and are fine, but new work is overwhelmingly minimal-API style, and since .NET 10 it has caught up on the last big gaps (validation, SSE, OpenAPI 3.1).

The building blocks:

- **Route groups**: `app.MapGroup("/todos")` gives a shared prefix plus shared metadata (tags, auth, filters). Think `[RoutePrefix]` + a controller-level `[Authorize]`, but composable.
- **TypedResults**: return `TypedResults.Ok(x)` / `NotFound()` instead of `Results.*`. Declare a union like `Results<Ok<Todo>, NotFound>` as the return type and the compiler checks every path, while OpenAPI metadata is inferred automatically. Replaces `[ProducesResponseType]` clutter.
- **Endpoint filters**: `IEndpointFilter` is the minimal-API analogue of `IActionFilter` (the old `ActionFilterAttribute`). Wrap-the-handler middleware scoped to an endpoint or group.
- **Built-in validation (new in 10)**: call `builder.Services.AddValidation()` and DataAnnotations attributes (and `IValidatableObject`) on your parameter types are enforced *before* the handler runs, producing a 400 problem-details response. Before .NET 10 you hand-rolled this or pulled in FluentValidation via a filter. Note: without `AddValidation()`, nothing validates and nothing warns you.
- **Built-in OpenAPI**: `AddOpenApi()` + `MapOpenApi()` (package `Microsoft.AspNetCore.OpenApi`) serves `/openapi/v1.json`. .NET 10 defaults to OpenAPI 3.1 and can also serve YAML. Swashbuckle was dropped from the templates in .NET 9; you add a UI (Scalar, Swagger UI) separately.
- **Server-Sent Events (new in 10)**: `TypedResults.ServerSentEvents(IAsyncEnumerable<...>, eventType)` streams one-way events to a browser `EventSource`. Simpler than SignalR when you only push server to client.

```csharp
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddValidation();
builder.Services.AddOpenApi();
builder.Services.AddSingleton<TodoStore>();

var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

var todos = app.MapGroup("/todos").WithTags("Todos");

todos.MapGet("/{id:int}", Results<Ok<Todo>, NotFound> (int id, TodoStore s) =>
    s.Find(id) is { } t ? TypedResults.Ok(t) : TypedResults.NotFound());

todos.MapPost("/", (CreateTodo input, TodoStore s) =>
{
    var t = s.Add(input.Title!);
    return TypedResults.Created($"/todos/{t.Id}", t);
}).AddEndpointFilter<TimingFilter>();

app.Run();

public record Todo(int Id, string Title, bool Done);

public class CreateTodo
{
    [Required, MinLength(3)] public string? Title { get; set; }
}

public class TodoStore
{
    private readonly List<Todo> _items = [];
    private readonly Lock _gate = new();
    public Todo? Find(int id) { lock (_gate) return _items.FirstOrDefault(t => t.Id == id); }
    public Todo Add(string title) { lock (_gate) { var t = new Todo(_items.Count + 1, title, false); _items.Add(t); return t; } }
}

public class TimingFilter(ILogger<TimingFilter> log) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext ctx, EndpointFilterDelegate next)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = await next(ctx);
        log.LogInformation("{Path} took {Ms} ms", ctx.HttpContext.Request.Path, sw.ElapsedMilliseconds);
        return result;
    }
}
```

SSE endpoint (same app):

```csharp
using System.Runtime.CompilerServices;

app.MapGet("/ticks", (CancellationToken ct) =>
    TypedResults.ServerSentEvents(Ticks(ct), eventType: "tick"));

static async IAsyncEnumerable<string> Ticks([EnumeratorCancellation] CancellationToken ct)
{
    var n = 0;
    using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
    while (await timer.WaitForNextTickAsync(ct)) yield return $"tick {++n}";
}
```

Browser side: `new EventSource('/ticks').addEventListener('tick', e => console.log(e.data))`. (Overloads taking `SseItem<T>` from `System.Net.ServerSentEvents` exist for setting event IDs and retry hints.)

## Then vs now

| 2020-era | Now (.NET 10) |
|---|---|
| `ApiController` classes, `[HttpGet]`, `[Route]` | `MapGroup` + `MapGet`/`MapPost` on lambdas or static methods |
| `ActionResult<T>` + `[ProducesResponseType]` | `Results<Ok<T>, NotFound>` with `TypedResults`; metadata inferred |
| `ActionFilterAttribute` / FluentValidation glue | `IEndpointFilter`; `AddValidation()` for DataAnnotations |
| Swashbuckle for Swagger JSON | `AddOpenApi()` / `MapOpenApi()`, OpenAPI 3.1, YAML optional |
| SignalR or long-polling for server push | `TypedResults.ServerSentEvents` for one-way streams |

## Exercise

**Goal (30-60 min):** build `TodoApi`, a minimal API that will evolve over the coming weeks (Week 06 adds auth/errors/caching, Week 07 swaps the in-memory store for EF Core). If you kept a sample host from [[Week 04 - Generic Host and Dependency Injection]], bind its Options class here too.

```bash
dotnet new web -n TodoApi
cd TodoApi
dotnet add package Microsoft.AspNetCore.OpenApi
dotnet add package Microsoft.Extensions.Validation   # only if AddValidation does not resolve in your SDK
dotnet run
```

Requirements:

- [ ] `/todos` route group with GET list, GET by id, POST, PUT, DELETE, using `TypedResults` and `Results<...>` return types
- [ ] In-memory `TodoStore` registered in DI (thread-safe)
- [ ] `AddValidation()` on the create/update DTO: `Title` required, 3-100 chars; POST `{}` and confirm you get a 400 with errors, and the handler never runs
- [ ] An `IEndpointFilter` (class form with DI-injected logger) on the group that logs duration; plus one inline lambda filter that rejects requests missing an `X-Api-Version` header
- [ ] `AddOpenApi()`; fetch `/openapi/v1.json` and check the 400/404/201 responses appear without any `[ProducesResponseType]`
- [ ] `GET /todos/stream` SSE endpoint pushing a `todo-created` event whenever a todo is POSTed (hint: `System.Threading.Channels`)

**Stretch:** serve the YAML document via `app.MapOpenApi("/openapi/{documentName}.yaml")`; add a document transformer setting title and version; pin `OpenApiVersion` to 3.0 and diff the output.

## Self-check

1. What happens if you decorate a DTO with `[Required]` but forget `AddValidation()`?
2. Why prefer `Results<Ok<Todo>, NotFound>` over returning `IResult`?
3. Where does an endpoint filter sit relative to middleware and the handler, and what can it modify?
4. Which OpenAPI version does .NET 10 emit by default, and how do you serve YAML?
5. When would you pick SSE over SignalR, and what cancels the server-side enumeration when the client disconnects?

### Answers

> [!note]- Answers
> 1. Nothing is validated and nothing warns you; invalid input reaches the handler.
> 2. The compiler enforces that every return path is one of the declared types, and OpenAPI response metadata is inferred from the union (no `[ProducesResponseType]`).
> 3. It runs after routing/middleware, wrapping the handler: it can inspect/replace arguments, short-circuit with its own result, or alter the result returned by `next`.
> 4. OpenAPI 3.1 (3.0 in .NET 9). Map a route ending in `.yaml`/`.yml` with `{documentName}` kept in the pattern.
> 5. SSE for simple one-way server-to-browser streaming over plain HTTP; SignalR when you need bidirectional messaging, groups, or fallbacks. The request's `CancellationToken` (surfaced via `[EnumeratorCancellation]`) stops the enumeration.

## Further reading

- [Minimal APIs quick reference](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-10.0)
- [Filters in Minimal API apps](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/min-api-filters?view=aspnetcore-10.0)
- [Validation in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/validation) and [What's new in ASP.NET Core in .NET 10](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-10.0?view=aspnetcore-10.0)

## Next week

[[Week 06 - Cross-cutting Web Concerns]]: ProblemDetails, auth, rate limiting, HybridCache and resilience for the same TodoApi.
## Raw Notes


## Key Terms
- 

## Questions / Follow-ups
- 

## Related
- [[_Course Home]]