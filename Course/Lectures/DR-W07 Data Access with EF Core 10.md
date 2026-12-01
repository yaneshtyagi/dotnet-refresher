---
course: Dotnet Refresher
type: lecture
date: 2026-11-30
lecture_no:
topic: Data Access with EF Core 10
tags:
  - lecture
trump: T
---
# Week 07 - Data Access with EF Core 10

> [!info] Compile note
> The .NET 10 SDK could not be installed in the environment that generated this lesson (network allowlist), so the code samples were **not compile-tested**. API names were checked against the official EF Core 10 "What's new" page. Expect to fix a using or two.

## Concept

**EF Core is not EF6 with a new name.** If your last serious EF was EF6, three shifts matter. No more EDMX, lazy loading by default, or `DbContext` constructed with a connection string. A `DbContext` is a DI-registered scoped service with `DbContextOptions<T>`. LINQ translation is strict: since EF Core 3, anything that can't be translated to SQL throws instead of silently evaluating on the client. And the API is async-first.

**EF Core 10** (LTS, supported until Nov 2028, needs the .NET 10 SDK/runtime) adds the following:

- **Complex types**: value-semantics types with no identity, mapped to columns in the owner's table or to a single JSON column via `ComplexProperty(...).ToJson()`. They now support optional (nullable) complex types. Prefer these over owned entities for value objects like `Address` or `Money`.
- **Named query filters**: multiple global filters per entity (soft delete + tenant), each switched off individually.
- **`LeftJoin` / `RightJoin`**: the .NET 10 LINQ operators, which EF translates to real outer joins. No more `GroupJoin/SelectMany/DefaultIfEmpty`.
- **`ExecuteUpdateAsync` with a normal lambda**: conditional `SetProperty` calls with plain `if`.

Other tools: **compiled models** (`dotnet ef dbcontext optimize`) cut startup time for large models. Check the docs' limitations list before adopting, since some features (global query filters, historically) were not supported. **Dapper** still fits for hot read paths, reporting queries and hand-tuned SQL. Using both on one connection is normal.

```csharp
public class Order
{
    public int Id { get; set; }
    public required string Number { get; set; }
    public bool IsDeleted { get; set; }
    public int TenantId { get; set; }
    public required Address ShippingAddress { get; set; }   // complex type -> JSON
    public Address? BillingAddress { get; set; }            // optional (new in EF 10)
}
public class Address { public required string Street { get; set; } public required string City { get; set; } }

public class ShopDb(DbContextOptions<ShopDb> options, ITenantProvider tenant) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Order>(o =>
        {
            o.ComplexProperty(x => x.ShippingAddress, c => c.ToJson());
            o.ComplexProperty(x => x.BillingAddress, c => c.ToJson());
            o.HasQueryFilter("SoftDelete", x => !x.IsDeleted);
            o.HasQueryFilter("Tenant", x => x.TenantId == tenant.TenantId);
        });
    }
}
```

```csharp
// Register (Program.cs)
builder.Services.AddDbContext<ShopDb>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("shop")));

// Bypass only one filter, e.g. for an admin "trash" view
var trash = await db.Orders.IgnoreQueryFilters(["SoftDelete"]).Where(o => o.IsDeleted).ToListAsync();

// Conditional bulk update, no tracking, one SQL statement
await db.Orders.Where(o => o.Number.StartsWith("T-"))
    .ExecuteUpdateAsync(s => { s.SetProperty(o => o.IsDeleted, true); });
```

**Testing the data layer.** Don't mock `DbContext`. Run the real engine: `WebApplicationFactory<Program>` boots your app in-process, and **Testcontainers** starts a throwaway PostgreSQL in Docker. In the factory you remove the production `DbContextOptions<ShopDb>` registration and re-add the context with the container's connection string. The old "SQLite in-memory as a fake" trick hides provider differences (JSON, collations); the in-memory provider is worse.

## Then vs now

| Concern | 2020-era way | Now (.NET 10 / EF Core 10) |
|---|---|---|
| Value objects | Owned entities (`OwnsOne`), table-split only | Complex types with value semantics, optional, JSON column via `ToJson()` |
| Soft delete + multi-tenant | One global filter, `IgnoreQueryFilters()` drops both | Named filters, ignore one by name |
| Outer join in LINQ | `GroupJoin` + `SelectMany` + `DefaultIfEmpty` | `LeftJoin` / `RightJoin` |
| Conditional bulk update | Load, mutate, `SaveChanges` (or raw SQL) | `ExecuteUpdateAsync` with a regular lambda |
| DB in integration tests | In-memory provider / SQLite fake | `WebApplicationFactory` + Testcontainers real engine |

## Exercise

**Goal (30-60 min):** add a real data layer to the sample minimal API you have been evolving since [[Week 05 - Minimal APIs]] / [[Week 06 - Cross-cutting Web Concerns]] (an orders API works; adapt if yours differs), and cover it with one containerised integration test.

Starting commands:

```bash
dotnet add package Microsoft.EntityFrameworkCore --version 10.*
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 10.*
dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.*
dotnet tool install --global dotnet-ef
dotnet new xunit -n Shop.Tests
cd Shop.Tests
dotnet add package Microsoft.AspNetCore.Mvc.Testing --version 10.*
dotnet add package Testcontainers.PostgreSql
dotnet add reference ../YourApi/YourApi.csproj
```

Requirements:

- [ ] `Order` entity with `Address` as a complex type mapped to JSON (as above), plus an optional `BillingAddress`.
- [ ] Two named query filters (`SoftDelete`, `Tenant`); `ITenantProvider` is a scoped service returning a fixed tenant for now.
- [ ] `dotnet ef migrations add Initial` and apply it at startup in Development only (`Database.MigrateAsync()`).
- [ ] `POST /orders`, `GET /orders/{id}`, and `DELETE /orders/{id}`, where DELETE soft-deletes via `ExecuteUpdateAsync`.
- [ ] `GET /orders/report` using `LeftJoin` against a second table (e.g. `Customers`) so orders without a customer still appear.
- [ ] Integration test: a `WebApplicationFactory<Program>` subclass (add `public partial class Program;` to your API) that starts a `PostgreSqlContainer` in `IAsyncLifetime`, swaps `DbContextOptions<ShopDb>` for the container connection string, then asserts create → get → delete → get returns 404.

**Stretch:** add a Dapper read endpoint (`Dapper` package) for the report using the same connection (`db.Database.GetDbConnection()`), then compare the generated SQL with `ToQueryString()`. Try `dotnet ef dbcontext optimize` and note what breaks with your query filters.

## Self-check

1. Why did EF Core 3 stop client-side evaluation of untranslatable LINQ, and what do you see now instead?
2. What is the practical difference between an owned entity and a complex type in EF Core 10?
3. With the two named filters above, which call returns soft-deleted orders from *other* tenants too, and which only soft-deleted ones from the current tenant?
4. Why does `ExecuteUpdateAsync` not need `SaveChangesAsync`, and what does it bypass?
5. Why is an in-memory/SQLite fake a poor stand-in for PostgreSQL JSON columns in tests?

### Answers

> [!note]- Answers
> 1. Silent client evaluation could pull entire tables into memory and hid performance bugs. Now EF throws an `InvalidOperationException` at query time, and you rewrite the query or deliberately call `AsEnumerable()`.
> 2. Complex types have no identity, are compared and copied by value (`a.Billing = a.Shipping` works), and can be optional or structs. Owned entities are still entities with a hidden key and reference semantics.
> 3. `IgnoreQueryFilters()` with no arguments disables all filters, so it returns soft-deleted orders from all tenants. `IgnoreQueryFilters(["Tenant"])` would also include other tenants but keep `SoftDelete`. `IgnoreQueryFilters(["SoftDelete"])` keeps the tenant filter and returns only the current tenant's deleted ones.
> 4. It issues a single `UPDATE` statement directly, immediately. It bypasses the change tracker, so tracked entities become stale, and it skips `SaveChanges` interceptors and concurrency tokens unless you add them to the `WHERE`.
> 5. Different providers translate JSON paths, collations, and types differently, so tests pass against the fake and fail in production. A real engine in a container removes that gap.

## Further reading

- [What's new in EF Core 10](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/whatsnew)
- [Testing an ASP.NET Core web app with Testcontainers (Docker guide)](https://docs.docker.com/guides/testcontainers-dotnet-aspnet-core/)
- [Integration tests in ASP.NET Core (Microsoft Learn)](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests)

## Next week

[[Week 08 - Architecture Patterns]]: modular monolith vs microservices, vertical slices vs clean architecture, CQRS without ceremony, Result pattern, domain events, outbox.

## Raw Notes


## Key Terms
- 

## Questions / Follow-ups
- 

## Related
- [[_Course Home]]