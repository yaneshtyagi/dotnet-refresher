---
course: Dotnet Refresher
type: lecture
date: 2026-10-27
lecture_no: 3
topic: C# 13 and 14 plus Nullability
tags:
  - lecture
trump: T
---
# Week 03 - C# 13 and 14 plus Nullability

> Samples in this lesson were compile-tested on the .NET 10.0.113 SDK (C# 14). The NuGet-package variant of a file-based app could not be tested in the authoring sandbox (no NuGet access); the no-package variant was run.

## Concept

Last week ([[Week 02 - C# 11 and 12]]) closed out the "syntax sugar" era. This week is the last language stop: C# 13/14 plus the one feature you must have *on* in every project, nullable reference types (NRT).

**Nullability done right.** `<Nullable>enable</Nullable>` is on in every `dotnet new` template. It is compile-time only, a Roslyn flow analysis, so nothing changes at runtime. Rules of thumb: annotate honestly (`string?` means "may be null"), prefer `required`/constructors so non-nullable properties are really set, treat `!` as a code smell, and teach the compiler your helper methods with attributes such as `[NotNullWhen(true)]`, `[MaybeNullWhen(false)]`, `[MemberNotNull]`, `[AllowNull]`. For legacy code, migrate file by file with `#nullable enable` and turn on `<WarningsAsErrors>nullable</WarningsAsErrors>` once clean. Watch the holes: `default(T)` structs and `new string[10]` hold nulls with no warning, and deserialized data is never verified.

**C# 13** (.NET 9): `params` now accepts any collection type (`ReadOnlySpan<T>`, `IEnumerable<T>`, `List<T>`...), so `params ReadOnlySpan<T>` gives allocation-free variadics; a new `System.Threading.Lock` type that `lock` recognises (just change the field type from `object`); the `\e` escape for ANSI sequences; `^` indexers in object initializers.

**C# 14** (.NET 10), the big three:

- **`field` keyword**: write a custom accessor without declaring a backing field. Gone is the private-field-plus-property boilerplate. Caveat: a member already named `field` now clashes; use `@field`.
- **Extension members**: `extension` blocks add extension *properties* and *static* members, not just methods. This is the long-awaited fix for the "extension methods only" limitation you lived with in the LINQ era.
- **Null-conditional assignment**: `customer?.Order = Load();` and `?.` on compound assignment (`+=`). The right side only evaluates when the left is non-null. `++`/`--` are not allowed.

```csharp
class Customer
{
    public required string Email
    {
        get;                                          // auto-implemented getter
        set => field = value.Trim().ToLowerInvariant(); // 'field' = compiler backing field
    }
    public string Greeting => field ??= $"Hello {Email}"; // lazy, no explicit field
}

static class Ext
{
    extension<T>(IEnumerable<T> source)       // instance-style extension members
    {
        public bool IsEmpty => !source.Any();  // an extension PROPERTY
    }
    extension(int)                            // receiver type only => static members
    {
        public static int? TryParseOrNull(string s) => int.TryParse(s, out var r) ? r : null;
    }
}

// usage
IEnumerable<int> xs = [];
Console.WriteLine(xs.IsEmpty);                // True
Console.WriteLine(int.TryParseOrNull("42"));  // 42
Customer? c = Find();
c?.Email = "new@x.com";                       // no-op when c is null
```

**File-based apps** (SDK 10): `dotnet run app.cs` runs a single file with no `.csproj`, like a typed, compiled script. Directives sit at the top: `#:package Spectre.Console@*`, `#:sdk Microsoft.NET.Sdk.Web`, `#:property PublishAot=false`, `#:project ../Lib/Lib.csproj`. Pass args after `--`. When it outgrows a script, `dotnet project convert app.cs` generates a real project. Note that Native AOT is the default for `dotnet publish` of these files; set `PublishAot=false` if you use reflection-heavy libraries.

```csharp
#:property PublishAot=false
var path = args.Length > 0 ? args[0] : ".";
foreach (var f in Directory.EnumerateFiles(path).Take(3)) Console.WriteLine(Path.GetFileName(f));
```

## Then vs now

| Concern | 2020-era (C# 9) | Now (C# 14 / .NET 10) |
|---|---|---|
| Property with validation | Private field + full property | `set => field = ...` |
| Extension props / static helpers | Only extension *methods*; static `FooExtensions` classes | `extension` blocks with properties and static members |
| Null-guarded assignment | `if (x != null) x.Prop = v;` | `x?.Prop = v;` |
| Variadic args | `params T[]` (allocates) | `params ReadOnlySpan<T>` / `IEnumerable<T>` |
| Locking | `lock (object)` with Monitor | `lock (Lock)` using `Lock.EnterScope()` |
| Quick utility | New console project + csproj | `dotnet run tool.cs` with `#:` directives |

## Exercise

**Goal (30-60 min):** build a tiny log-triage tool as a file-based app, then harden a model class with NRT and the new C# 14 features. If you kept a sample app from Weeks 1-2, reuse its model types in step 3; otherwise use the types below. The tool becomes the CLI companion to the sample app that evolves from Week 4 onward.

```bash
mkdir week03 && cd week03
echo 'Console.WriteLine("hi");' > triage.cs
dotnet run triage.cs
dotnet new console -n Models --use-program-main false   # for step 3 (optional)
```

Requirements:

- [ ] `triage.cs` takes a folder path (default `.`), reads `*.log` files, and counts lines containing `ERROR` per file. Use `#:property PublishAot=false`.
- [ ] Add a `LogFile` record/class with a `required string Path` whose setter normalises with `field` (e.g. `Path.GetFullPath`).
- [ ] Write an `extension<T>(IEnumerable<T>)` block with an `IsEmpty` property, and an `extension(string)` static member (e.g. `string.IsNullOrBlank`).
- [ ] Write `bool TryGetSummary(string name, [NotNullWhen(true)] out Summary? s)`, and use it with no `!`.
- [ ] Use `report?.Header = "..."` on a nullable `Report` and show it is skipped when null.
- [ ] Add a `Log(params ReadOnlySpan<string> parts)` helper.
- [ ] Enable `<Nullable>enable</Nullable>` plus `<WarningsAsErrors>nullable</WarningsAsErrors>` in a project version (`dotnet project convert triage.cs`) and fix every warning.

**Stretch:** replace an `object` lock in a counter class with `Lock`, and add `#:package Spectre.Console@*` to render the results as a table.

## Self-check

1. What does `field` refer to, and what breaks if your class already has a member called `field`?
2. What is the difference between `extension<T>(IEnumerable<T> s)` and `extension<T>(IEnumerable<T>)` in terms of what you can declare?
3. In `a?.B = Compute();`, when is `Compute()` called? Is `a?.Count++` legal?
4. Does enabling NRT change generated IL or runtime behavior? Name two situations where a non-nullable reference can still be null at runtime.
5. Why is Native AOT a gotcha for file-based apps by default?

### Answers

> [!note]- Answers
> 1. The compiler-synthesised backing field for that property. An existing member named `field` can clash; disambiguate with `@field` or `this.field`, or rename.
> 2. With a receiver parameter name you declare instance-style members (called on a value). With only the type, you declare static members, called as if on the type itself (`int.TryParseOrNull(...)`).
> 3. Only when `a` is non-null; it is short-circuited otherwise. `++`/`--` are not allowed with null-conditional access; compound assignments like `+=` are.
> 4. No, it is compile-time analysis only. Examples: `new string[n]` elements, `default(struct)` fields, deserialization/reflection/ORM-populated members, and `!` misuse.
> 5. `dotnet publish` on a file-based app uses `PublishAot` by default, so reflection-heavy libraries may fail or trim badly. Opt out with `#:property PublishAot=false`.

## Further reading

- [What's new in C# 14](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-14)
- [What's new in C# 13](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-13)
- [File-based apps in the .NET SDK](https://learn.microsoft.com/dotnet/core/sdk/file-based-apps)
- [Nullable reference types](https://learn.microsoft.com/dotnet/csharp/nullable-references)

## Next week

Language track done; now the plumbing: [[Week 04 - Generic Host, DI and Configuration]], where `Startup.cs` finally retires.


## Raw Notes


## Key Terms
- 

## Questions / Follow-ups
- 

## Related
- [[Course Home]]