---
course: Dotnet Refresher
type: lecture
date: 2026-11-30
lecture_no:
topic: Architecture Patterns
tags:
  - lecture
trump: T
---
# Week 08 - Architecture Patterns

> Note: .NET SDK could not be installed in the run environment (network allowlist), so the samples below were **not compile-tested**. They use only BCL types and plain C#; paste into a `dotnet new web` project to verify.

## Concept

You left the field in the era of "N-layer + repository + MediatR everywhere". The vocabulary has shifted toward *fewer moving parts*. Five ideas cover most of it.

**1. Modular monolith first.** One deployable, but split into modules with a hard boundary: each module owns its data (own schema or DbContext), exposes a small public API (an interface or integration events), and nobody reaches into another module's tables. It is SOA discipline without the WCF tax. Extract a module into a service later only when you have a real reason (independent scaling, team ownership, different release cadence). Microservices are an organisational scaling tool, not a starting point.

**2. Vertical slices vs clean architecture.** Clean/onion architecture organises by technical layer (Domain, Application, Infrastructure). Vertical slices organise by feature: one folder holds the endpoint, request, validation, handler and query for `PlaceOrder`. Pragmatic default: slices for the application edge, a rich domain model only where invariants are genuinely complex.

**3. CQRS without ceremony.** Separate *writes* (load aggregate, enforce rules, save) from *reads* (project straight to a DTO with a query, skip the domain model). No separate databases, no event bus required. A handler is just a class with a method.

**4. Result pattern.** Expected failures (validation, not found, conflict) are return values, not exceptions. Exceptions stay for the unexpected. This pairs naturally with `TypedResults` from Week 5.

**5. Domain events + outbox.** An aggregate records events; you persist state and the events in the *same transaction* (the outbox table); a background worker publishes them. That gives reliable at-least-once messaging with no distributed transaction (the old MSDTC world).

**Mediator licensing note.** MediatR v13 (announced July 2025) moved to a dual license (RPL 1.5 plus a commercial license); the community tier is free below US$5M annual revenue and requires registering a key. Earlier versions keep their original terms. MassTransit v9 also went commercial while v8 stays open source. Given a handler is just an interface, many teams now hand-roll dispatch via DI (below), which is about 20 lines.

```csharp
// Result pattern + hand-rolled handler, no library
public readonly record struct Error(string Code, string Message);

public readonly struct Result<T>
{
    public T? Value { get; }
    public Error? Error { get; }
    public bool IsSuccess => Error is null;
    private Result(T? v, Error? e) { Value = v; Error = e; }
    public static Result<T> Ok(T value) => new(value, null);
    public static Result<T> Fail(Error e) => new(default, e);
}

public interface IHandler<in TRequest, TResponse>
{
    Task<Result<TResponse>> Handle(TRequest request, CancellationToken ct);
}

public sealed record PlaceOrder(Guid CustomerId, decimal Total);
public sealed record OrderPlaced(Guid OrderId);

public sealed class PlaceOrderHandler : IHandler<PlaceOrder, OrderPlaced>
{
    public Task<Result<OrderPlaced>> Handle(PlaceOrder r, CancellationToken ct) =>
        Task.FromResult(r.Total <= 0
            ? Result<OrderPlaced>.Fail(new("order.invalid_total", "Total must be positive"))
            : Result<OrderPlaced>.Ok(new(Guid.NewGuid())));
}
```

```csharp
// Program.cs: slice wired as a minimal API endpoint
builder.Services.AddScoped<IHandler<PlaceOrder, OrderPlaced>, PlaceOrderHandler>();

app.MapPost("/orders", async (PlaceOrder cmd,
    IHandler<PlaceOrder, OrderPlaced> h, CancellationToken ct) =>
{
    var result = await h.Handle(cmd, ct);
    return result.IsSuccess
        ? Results.Created($"/orders/{result.Value!.OrderId}", result.Value)
        : Results.Problem(detail: result.Error!.Value.Message,
                          statusCode: 422, title: result.Error.Value.Code);
});
```

## Then vs now

| Concern | 2020-era way | Current way |
|---|---|---|
| Project structure | Layers: Controllers / Services / Repositories | Feature slices (folder per use case), modules per bounded context |
| Decomposition | Jump to microservices | Modular monolith, extract on proven need |
| In-process dispatch | MediatR everywhere (free, Apache) | Direct handlers via DI, or a mediator knowing the license terms (MediatR v13+ dual-licensed) |
| Error handling | Throw exceptions for validation/not-found | `Result<T>` for expected failures, `ProblemDetails` at the edge |
| Reliable messaging | Publish after `SaveChanges` and hope, or MSDTC | Transactional outbox + background publisher |

## Exercise

**Goal (30-60 min):** build a tiny modular monolith with two modules, `Orders` and `Billing`, communicating only through an integration event, with an in-memory outbox. This builds on the Week 4 host/DI sample and the Week 5 minimal API sample; reuse that app if you still have it.

```bash
dotnet new web -n ModularShop
cd ModularShop
mkdir Modules Modules/Orders Modules/Billing Shared
```

Requirements:

- [ ] `Shared/Result.cs` with `Result<T>` and `Error` (from the Concept section)
- [ ] `Modules/Orders/PlaceOrder.cs`: request, handler, and endpoint mapped via an `MapOrdersEndpoints(this IEndpointRouteBuilder)` extension (one slice, one file)
- [ ] `Modules/Orders` exposes a public `OrderPlacedIntegrationEvent` record in a `Contracts` namespace; `Billing` may reference only that namespace, never Orders internals
- [ ] An `IOutbox` (singleton, backed by `ConcurrentQueue<object>`) that the Orders handler writes to
- [ ] A `BackgroundService` that drains the outbox every second and calls `IEventHandler<T>` implementations registered by Billing (log "Invoice created for order X")
- [ ] Each module has `AddOrdersModule(this IServiceCollection)` / `AddBillingModule(...)` so `Program.cs` stays about 10 lines
- [ ] Invalid total returns 422 `ProblemDetails` via the Result, not an exception

**Stretch:** make `internal` the default for all module types except the contracts and the `Add*Module`/`Map*` extensions, then add an architecture test (a plain xUnit test using reflection) that fails if `Billing` references any `Orders` type outside `Contracts`. Second stretch: swap the in-memory queue for an EF Core table and write the event row in the same `SaveChanges` as the order (Week 7).

## Self-check

1. Why is a modular monolith usually a better starting point than microservices, and what is the signal to extract a module?
2. What is the difference between organising by layer and by vertical slice? When would you still want a rich domain model?
3. Why does the outbox pattern avoid the need for a distributed transaction?
4. When should you return a `Result<T>` and when should you throw?
5. What changed with MediatR at v13, and what are two ways to respond?

### Answers

> [!note]- Answers
> 1. One deployable means simple operations, in-process calls, and a single transaction, while module boundaries preserve the option to split. Extract when you need independent scaling, release cadence, or team ownership that the boundary already supports.
> 2. Layers group by technical role, so a feature change touches every folder; slices group all code for one use case. Keep a rich domain model where invariants are complex and shared across several use cases.
> 3. State change and the event record are committed in one local database transaction. A separate worker publishes later, giving at-least-once delivery. Consumers must be idempotent.
> 4. Result for expected, business-level outcomes (validation, not found, conflict); exceptions for the unexpected (bugs, infrastructure faults), handled by global exception handling and ProblemDetails.
> 5. It moved to a dual license (RPL 1.5 plus commercial); the community tier is free under US$5M revenue with key registration. Options: pin to an earlier pre-change version, buy or register a license, or replace it with direct handlers or a custom mediator.

## Further reading

- [Common web application architectures (Microsoft Learn)](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)
- [Handle errors in ASP.NET Core APIs: ProblemDetails (Microsoft Learn)](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api)
- [AutoMapper and MediatR commercial editions launch (Jimmy Bogard)](https://www.jimmybogard.com/automapper-and-mediatr-commercial-editions-launch-today/)

*(The first two links are well-known Microsoft Learn pages and were not individually fetched in this run; the third was verified.)*

## Next week

[[Week 09 - .NET Aspire]]: app host, service discovery, the dashboard, and OpenTelemetry.

## Raw Notes


## Key Terms
- 

## Questions / Follow-ups
- 

## Related
- [[_Course Home]]