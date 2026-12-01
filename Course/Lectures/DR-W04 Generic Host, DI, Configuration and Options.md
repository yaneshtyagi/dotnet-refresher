---
course: Dotnet Refresher
type: lecture
date: 2026-11-06
lecture_no: 4
topic: Generic Host, DI, Configuration and Options
tags:
  - lecture
trump: T
---
# Week 04 - Generic Host, DI, Configuration and Options

> Note: no .NET SDK could be installed in this unattended run (network blocked), so the samples were **not compile-tested**. They use only APIs I checked against Microsoft Learn; if one fails to build, tell me which and I'll fix it in the next lesson.

## Concept

**The Generic Host replaces `Startup.cs`.** In 2020 you had `Program.Main` building an `IHostBuilder`, then `Startup.ConfigureServices` and `Startup.Configure`. Now there is no `Startup`. `WebApplication.CreateBuilder(args)` (web) or `Host.CreateApplicationBuilder(args)` (workers, console, tools) gives you a builder where `Services`, `Configuration`, `Logging` and `Environment` are all plain properties. You register things, call `Build()`, then wire the pipeline on the same `app`. It is one file top to bottom, and the same DI/config/logging stack works for web, worker services and CLI tools. Think of it as Web API's `HttpConfiguration` + Unity/Autofac + `ConfigurationManager` + log4net, merged and built in.

**Configuration** is layered, last wins: `appsettings.json`, `appsettings.{Environment}.json`, user secrets (Development only), environment variables (`Mail__Host` maps to `Mail:Host`), then command-line args. No more `web.config` transforms.

**DI** is the built-in container, now with **keyed services**: register several implementations of one interface under a key (any object, usually a string or enum) and request one with `[FromKeyedServices("key")]`. This retires most hand-rolled "factory/resolver by name" classes. One .NET 10 gotcha: `GetKeyedService(..., KeyedService.AnyKey)` now throws, and `GetKeyedServices` no longer returns `AnyKey` registrations, so look up specific keys.

**Options pattern**: bind a config section to a typed class, inject `IOptions<T>` (singleton snapshot at startup), `IOptionsSnapshot<T>` (per-request, reloads, scoped only) or `IOptionsMonitor<T>` (singleton-safe, change notifications). Validate at startup so bad config fails the deploy, not the first request.

**Logging** is `ILogger<T>` everywhere. For hot paths use the `[LoggerMessage]` source generator instead of string interpolation.

```csharp
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<MailOptions>()
    .BindConfiguration("Mail")
    .ValidateOnStart();                       // fail fast at host start
builder.Services.AddSingleton<IValidateOptions<MailOptions>, MailOptionsValidator>();

builder.Services.AddKeyedSingleton<INotifier, EmailNotifier>("email");
builder.Services.AddKeyedSingleton<INotifier, SmsNotifier>("sms");

var app = builder.Build();
app.MapGet("/notify", ([FromKeyedServices("email")] INotifier n) => n.Send("hello"));
app.Run();

public interface INotifier { string Send(string message); }

public sealed class MailOptions
{
    [System.ComponentModel.DataAnnotations.Required] public required string Host { get; set; }
    [System.ComponentModel.DataAnnotations.Range(1, 65535)] public int Port { get; set; } = 25;
}

[OptionsValidator] // source-generated IValidateOptions<MailOptions> from the attributes above
public partial class MailOptionsValidator : IValidateOptions<MailOptions>;

public sealed class SmsNotifier : INotifier { public string Send(string m) => $"sms: {m}"; }

public sealed partial class EmailNotifier(IOptions<MailOptions> options, ILogger<EmailNotifier> logger) : INotifier
{
    public string Send(string message)
    {
        LogSending(options.Value.Host, message.Length);
        return $"email via {options.Value.Host}: {message}";
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sending via {Host} ({Length} chars)")]
    private partial void LogSending(string host, int length);
}
```

Worker-style hosts look the same: `Host.CreateApplicationBuilder(args)`, `builder.Services.AddHostedService<MyWorker>()`, `await builder.Build().RunAsync()`. In Development the container also validates scopes and the dependency graph at build, catching captive dependencies (a singleton holding a scoped service) early.

## Then vs now

| 2020-era | Now |
|---|---|
| `Startup.ConfigureServices` / `Configure` | Everything in `Program.cs` on the builder and `app` |
| `IWebHostBuilder`, `CreateDefaultBuilder` | `WebApplication.CreateBuilder` / `Host.CreateApplicationBuilder` |
| Name-based factory or `Func<string, T>` resolver | `AddKeyedSingleton` + `[FromKeyedServices]` |
| `Configure<T>()` plus hand-written validation, errors on first use | `AddOptions<T>().ValidateOnStart()` + `[OptionsValidator]` |
| `_logger.LogInformation($"...{x}")` | `[LoggerMessage]` partial methods (no allocation when level off) |

## Exercise

Goal: give a small app typed, validated config, two keyed implementations and generated logging. This builds on the sample app from earlier weeks; if you did not keep one, start fresh (about 45 minutes).

```bash
dotnet new web -n Refresher -f net10.0
cd Refresher
dotnet user-secrets init
```

Requirements:

- [ ] Add a `Mail` section to `appsettings.json` and bind it to `MailOptions` with `ValidateOnStart`.
- [ ] Add `[Required]` and `[Range]` attributes plus an `[OptionsValidator]` partial class.
- [ ] Break the config on purpose (remove `Host`) and confirm the app refuses to start with a clear message.
- [ ] Override `Mail:Host` with an environment variable (`Mail__Host=...`), then with `dotnet user-secrets set`, and observe precedence.
- [ ] Register two `INotifier` implementations as keyed singletons and inject each into a separate minimal API endpoint.
- [ ] Log with `[LoggerMessage]` in at least one class; set `Logging:LogLevel` in config to show and hide it without recompiling.
- [ ] Switch `EmailNotifier` to `IOptionsMonitor<MailOptions>` and change `appsettings.json` while running to see reload.

Stretch: add a `BackgroundService` (via `AddHostedService`) that logs the current `Mail:Host` every 10 seconds using `IOptionsMonitor<T>.OnChange`, and register a keyed service with an enum key instead of a string.

## Self-check

1. What replaced `Startup.ConfigureServices` and `Startup.Configure`, and where do they live now?
2. Which of `IOptions<T>`, `IOptionsSnapshot<T>`, `IOptionsMonitor<T>` can be injected into a singleton and still see config reloads?
3. What does `ValidateOnStart()` change compared with plain validation?
4. In .NET 10, what happens when you call `GetKeyedService(typeof(IFoo), KeyedService.AnyKey)`?
5. Why prefer `[LoggerMessage]` over `logger.LogInformation($"...")`?

### Answers

> [!note]- Answers
> 1. Nothing separate: you register on `builder.Services` and configure the pipeline on `app`, all in `Program.cs` (you can still split into extension methods).
> 2. `IOptionsMonitor<T>`. `IOptionsSnapshot<T>` is scoped (so not injectable into singletons) and `IOptions<T>` does not reload.
> 3. Options are validated when the host starts, so invalid config stops startup instead of failing on first access.
> 4. It throws `InvalidOperationException`; resolve specific keys instead.
> 5. It avoids allocations and string formatting when the level is disabled, keeps structured named placeholders, and gives compile-time checking of the template.

## Further reading

- [Options validation source generator](https://learn.microsoft.com/en-us/dotnet/core/extensions/options-validation-generator)
- [Compile-time logging source generation](https://learn.microsoft.com/en-us/dotnet/core/extensions/logger-message-generator)
- [Breaking change: GetKeyedService with AnyKey (.NET 10)](https://learn.microsoft.com/en-us/dotnet/core/compatibility/extensions/10.0/getkeyedservice-anykey)

## Next week

[[Week 05 - ASP.NET Core Minimal APIs]]: route groups, endpoint filters, TypedResults, validation, OpenAPI and Server-Sent Events.

## Raw Notes


## Key Terms
- 

## Questions / Follow-ups
- 

## Related
- [[Course Home]]