---
course: Dotnet Refresher
type: lecture
date: 2026-11-06
lecture_no: 2
topic: CS 11 and 12
tags:
  - lecture
trump: T
---
# Week 02 - C# 11 and 12

> Note: no .NET SDK was reachable in the environment that generated this lesson, so the samples were **not compile-tested**. They were written carefully against the documented C# 11/12 behaviour; if one fails, trust the compiler and tell me.

Builds on [[Week 01 - One .NET and C# 10]] (file-scoped namespaces, implicit usings, record structs).

## Concept

C# 11 (2022) and C# 12 (2023) are mostly about *deleting ceremony* and making data-shaped code pleasant. Six features matter day to day.

**`required` members.** Mark a property/field `required` and the compiler forces every object initializer to set it. This is the long-missing middle ground between "constructor with 9 parameters" and "public setters that can be forgotten" (the old DTO/EF6 entity problem).

**Raw string literals.** `"""` ... `"""` strings need no escaping, strip common leading indentation, and with `$$"""` you interpolate using `{{x}}`, so JSON, SQL and regex stop looking like barbed wire.

**List patterns.** `[first, .., last]`, `[]`, `[var x]` work on arrays, lists and anything countable and indexable, and compose with the pattern matching you already know from C# 9.

```csharp
using System.Numerics;

var c = new Customer { Name = "Asha", Email = "asha@example.com" }; // omit Email => compile error

string json = $$"""
    { "name": "{{c.Name}}", "email": "{{c.Email}}" }
    """;   // closing quotes' indent is trimmed from every line

static string Describe(int[] xs) => xs switch
{
    []                         => "empty",
    [var only]                 => $"one: {only}",
    [var first, .., var last]  => $"{first}..{last}",
};

// Generic math: static abstract members on interfaces
static T Sum<T>(IEnumerable<T> xs) where T : INumber<T>
{
    T total = T.Zero;
    foreach (var x in xs) total += x;
    return total;
}

Console.WriteLine(Describe([4, 5, 6]));            // 4..6
Console.WriteLine(Sum([1.5m, 2.5m]) + Sum([1, 2])); // works for int, decimal, double...

public sealed class Customer
{
    public required string Name { get; init; }
    public required string Email { get; init; }
    public string? Phone { get; init; }
}
```

**Generic math (at a glance).** `INumber<T>`, `T.Zero`, operators as static abstract interface members: write one algorithm for all numeric types, no more `Sum(int)`/`Sum(decimal)` overloads. You will consume it far more often than author it.

**Primary constructors (classes/structs, C# 12).** Records had them since C# 9; now any type can. Parameters are in scope for the whole body but are **captured state, not properties**: mutable, no public surface. They shine for DI, replacing the "field + constructor + assignment" triplet.

**Collection expressions, alias any type, inline arrays.** `[1, 2, ..other]` creates arrays, `List<T>`, `Span<T>`, immutable collections, and so on, target-typed, with `..` as spread. `using Point = (int X, int Y);` can now alias tuples, arrays and pointers. `[InlineArray(n)]` is a fixed-size buffer struct mostly for runtime/library authors.

```csharp
using Point = (int X, int Y);          // alias any type (must precede type declarations)

int[] a = [1, 2, 3];
List<int> b = [..a, 4, 5];
Point origin = (0, 0);

public class OrderService(IOrderRepository repo, ILogger<OrderService> log)
{
    public async Task<Order?> GetAsync(int id)
    {
        log.LogInformation("Fetching {Id}", id);   // parameters used directly
        return await repo.FindAsync(id);
    }
}
public interface IOrderRepository { Task<Order?> FindAsync(int id); }
public record Order(int Id);
```

(`ILogger` needs `using Microsoft.Extensions.Logging;` in a real project; in a Web SDK project it is an implicit using.)

## Then vs now

| Concern | 2020-era (C# 9 / .NET 5) | Now (C# 12 / .NET 10) |
|---|---|---|
| Mandatory properties | Constructor overloads or hope; `[Required]` only at runtime | `required` enforced at compile time |
| JSON/SQL in code | `@"{ ""a"": 1 }"` with doubled quotes | `"""` raw literals, `$$"""` for interpolation |
| Inspect array shape | `if (xs.Length >= 2 && xs[0] == ...)` | `[var first, .., var last]` list patterns |
| DI class | private readonly fields + ctor + assignments | `class Svc(IRepo repo, ILogger<Svc> log)` |
| Building collections | `new List<int>(a) { 4 }` / `Concat().ToArray()` | `[..a, 4]` |

## Exercise

**Goal (30-60 min):** start the evolving sample app **Lms.Api** (a tiny course-catalog service) that later weeks extend with DI, minimal APIs, EF Core and Aspire. Continues the Week 1 sandbox if you kept it.

```bash
dotnet new web -n Lms.Api -f net10.0
cd Lms.Api
```

Requirements:

- [ ] Create `Course` as a class with `required` `Code` and `Title`, plus optional `Tags` initialised with a collection expression (`public List<string> Tags { get; init; } = [];`).
- [ ] Create `ICourseRepository` and an in-memory `CourseRepository` using a **primary constructor** (e.g. seeded from a `IReadOnlyList<Course>` parameter).
- [ ] Add a `CourseFormatter` that uses a **list pattern** on `Tags` (none / one / first-and-last) to produce a display string.
- [ ] Emit a course as JSON text using a `$$"""` raw string literal (just for practice; do not hand-roll JSON in real code).
- [ ] Add `using CourseCode = string;` and use it in the repository signatures; note whether it helps or hurts readability.
- [ ] Wire a `GET /courses` endpoint in `Program.cs` that returns the list (keep it simple; minimal APIs come in [[Week 05 - Minimal APIs]]).
- [ ] Build with warnings visible; deliberately omit a `required` member and read the error.

**Stretch:** write a generic `Average<T>(IEnumerable<T>) where T : INumber<T>` (hint: `T.CreateChecked(count)`), use it for course ratings of `int` and `double`, and try to find a case where a primary-constructor parameter is both captured and passed to a base class (read warning CS9107).

## Self-check

1. What does `required` guarantee, and what does it *not* guarantee (think nulls, and reflection-based creation)?
2. In `$$"""..."""`, how do you write a literal `{` and how do you interpolate a value?
3. Does `[var a, .., var b]` match a one-element array? What about `[_, ..]`?
4. A primary-constructor parameter `repo` is used in a method. Is it a field, a property, or something else? Can you reassign it?
5. Why can `List<int> b = [..a, 4];` and `Span<int> s = [1, 2];` both compile from the same syntax?

### Answers

> [!note]- Answers
> 1. Every object initializer (or constructor with `[SetsRequiredMembers]`) must assign the member; the compiler enforces it at call sites. It does not prevent assigning `null` to a non-nullable string through other means, and reflection-based creation is not checked (System.Text.Json honours `required` and throws on missing JSON properties; EF materialisation is separate).
> 2. With `$$`, interpolation is `{{value}}`; a single `{` or `}` is literal text.
> 3. No for the first (needs at least two elements: `a` and `b` are distinct positions). Yes for `[_, ..]` (at least one element).
> 4. Neither: the compiler captures it into a hidden field only if used in members. It is not publicly accessible, and yes, it can be reassigned (unlike a record's positional properties, which are generated public init properties).
> 5. Collection expressions are target-typed: the compiler builds whatever the target type supports (array, `List<T>` via collection initializer pattern, `Span<T>` via stack/inline buffer, types with a `[CollectionBuilder]` attribute). A bare `var x = [1, 2, 3];` has no target, so it does not compile in C# 12; give it a type.

## Further reading

- [What's new in C# 11](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-11)
- [What's new in C# 12](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-12)
- [Announcing C# 12 (.NET Blog)](https://devblogs.microsoft.com/dotnet/announcing-csharp-12/)

## Next week

[[Week 03 - C# 13 and 14 and Nullability]]: params collections, the `field` keyword, extension members, null-conditional assignment and file-based apps.

## Raw Notes


## Key Terms
- 

## Questions / Follow-ups
- 

## Related
- [[Course Home]]

