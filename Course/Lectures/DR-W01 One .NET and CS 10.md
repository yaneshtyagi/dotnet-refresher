---
course: Dotnet Refresher
type: lecture
date: 2026-10-15
lecture_no: 1
topic: One .NET and C# 10
tags:
  - lecture
trump: T
---
# Week 01 - One .NET and C# 10

## Concept

**Everything you knew as .NET Framework, .NET Core and .NET Standard is now one thing: ".NET".**

The history in four lines:

- **.NET Framework** (up to 4.8) was Windows-only and shipped with the OS. It is now in maintenance mode.
- **.NET Core** (1.0 to 3.1) was the cross-platform rewrite.
- **.NET Standard** was a contract (an API surface) that let one library run on both worlds.
- **.NET 5** dropped the "Core" and merged the lines. Today's releases (.NET 6, 7, 8, 9, 10) are one runtime, one base class library and one SDK, running on Windows, macOS and Linux (x64 and Arm64).

Release rhythm: a new version every November. **Even-numbered releases are LTS** (three years of support), odd ones are short-term. .NET 10 is the current LTS; .NET 8's support ends in November 2026, which is why you are starting on 10.

For libraries you no longer pick .NET Standard. You target `net10.0`, or multi-target (`net8.0;net10.0`) for wider reach. Use `netstandard2.0` only if you must still support .NET Framework consumers.

Projects are **SDK-style**: no file lists, no `packages.config`, globbing by default.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
```

The `dotnet` CLI replaces most of what Visual Studio used to do for you: `new`, `build`, `run`, `test`, `publish`, `add package`. `global.json` pins the SDK version per repo.{ }

**C# 10** (shipped with .NET 6) is your first stop on the language catch-up. Your .NET 10 SDK compiles with C# 14 by default, so all of this is available:

```csharp
// GlobalUsings.cs
global using System.Text.Json;

// Money.cs
namespace Billing;                       // file-scoped namespace: no extra indentation level

public readonly record struct Money(decimal Amount, string Currency);   // record struct

public record Address(string City, string Country);
public record Customer(string Name, Address Address);

public static class Rules
{
    public const string Prefix = "inv";
    public const string Tag = $"{Prefix}-2026";                          // const interpolated string

    public static bool IsIndian(Customer c) => c is { Address.Country: "IN" };   // extended property pattern
}
```

Also in C# 10: lambdas with natural types, `CallerArgumentExpression`, `with` on structs, and parameterless struct constructors. Top-level statements (C# 9) are what the console template now generates instead of `Main`.

## Then vs now

|Area|2020-era habit|Now|
|---|---|---|
|Platform|.NET Framework 4.x, Windows only, installed with the OS|.NET 10, cross-platform, side by side, self-contained publish|
|Shared libraries|.NET Standard 2.0|Target `net10.0`, multi-target if needed|
|Project file|Verbose csproj, `packages.config`|SDK-style csproj, `PackageReference`|
|Namespaces and usings|`namespace X { }` plus a wall of usings|File-scoped namespaces, global and implicit usings|
|Value-like DTOs|Class plus `Equals`/`GetHashCode` boilerplate|`record` or `readonly record struct`|

## Exercise

**Goal (30-45 min):** create `Ledger`, a small solution you will keep extending in later weeks.

```bash
dotnet new sln -n Ledger
dotnet new classlib -n Ledger.Core -f net10.0
dotnet new console -n Ledger.Cli -f net10.0
dotnet sln add Ledger.Core/Ledger.Core.csproj Ledger.Cli/Ledger.Cli.csproj
dotnet add Ledger.Cli/Ledger.Cli.csproj reference Ledger.Core/Ledger.Core.csproj
dotnet new globaljson
```

Note: on the .NET 10 SDK, `dotnet new sln` creates the newer XML `.slnx` format by default.

>[!note] If you are running net11.0 SDK
>Create the solution using the command `dotnet new classlib -f net11.0` and then manually update the project file `Ledger.Core/Ledger.Core.csproj` line `<TargetFramework>net11.0</TargetFramework>` with `net10.0.` SDK 11 can fully support framework 10 project. Only the CLI tooling restricts it.
>
>Update the framework version for CLI project and global.json as well.


Requirements:

- [ ] `Money` is a `readonly record struct`; `Customer` and `Address` are records
- [ ] Every file uses a file-scoped namespace
- [ ] One `GlobalUsings.cs` file; no redundant `using` lines elsewhere
- [ ] An invoice prefix built with a const interpolated string
- [ ] A rule method using an extended property pattern (customer country)
- [ ] `Ledger.Cli` prints a `Money` and a modified copy made with `with`
- [ ] Edit `global.json` so it pins your installed SDK, then run `dotnet --version` to confirm
- [ ] `dotnet publish Ledger.Cli -c Release -r linux-x64 --self-contained` (or your OS RID) and run the output

**Stretch:** multi-target `Ledger.Core` as `net8.0;net10.0`, build, and look at the output folders. Then run the published app on a second OS, in WSL, or in a container.

## Self-check

1. What do you target for a brand-new library instead of .NET Standard, and when would you still use `netstandard2.0`?
2. Which .NET releases are LTS, and how long are they supported?
3. Does a `record struct` get value-based equality? What does `readonly` add?
4. What does `<ImplicitUsings>enable</ImplicitUsings>` do, and where can you see the generated usings?
5. Write a pattern that matches a `Customer` whose address country is `"IN"` without nesting braces.

### Answers

> [!note]- Answers
> 
> 1. Target `net10.0` (or multi-target such as `net8.0;net10.0`). Use `netstandard2.0` only when you must support .NET Framework consumers.
> 2. Even-numbered releases (8, 10, 12...). Three years of support.
> 3. Yes, value-based equality and a generated `ToString`/`with` support. `readonly` makes the properties init-only, so the struct is immutable. Without it, a positional `record struct` has mutable properties.
> 4. It adds a set of global usings depending on the SDK (for example `System`, `System.Linq`, `System.Threading.Tasks`). They are generated into a `*.GlobalUsings.g.cs` file under `obj/`.
> 5. `c is { Address.Country: "IN" }`

## Further reading

- [What is .NET?](https://learn.microsoft.com/en-us/dotnet/core/introduction)
- [What's new in C# 10](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-10)
- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)

## Next week

[[Week 02 - C# 11 and 12]]: required members, raw string literals, list patterns, primary constructors and collection expressions.

> Samples were not compile-tested (no .NET SDK in the authoring environment); links were not re-verified.

## Related
- [[Course Home]]
- 