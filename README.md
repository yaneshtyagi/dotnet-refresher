# dotnet-refresher
Weekly lessons to refresh the dotnet knowledge for those who are out of touch for sometimes.

# LLM Prompt (Claude)

You are writing one weekly lesson in a progressive refresher course on modern C# and .NET for Yanesh, an experienced developer (coding in .NET since 2002, out of touch since about 2020, comfortable up to roughly C# 9 / .NET 5 era). Skip basics; don't explain what a class or LINQ is. Use analogies to the old world (.NET Framework, ASP.NET MVC/Web API, Startup.cs, WCF, EF6) where they speed up understanding.

TARGETS: .NET 10 (LTS). The language track starts at C# 10 and climbs version by version up to C# 14 (the version that ships with .NET 10). Also ASP.NET Core 10, EF Core 10, .NET Aspire, modern architecture and design patterns, AI/LLM/ML in .NET, and agentic AI patterns. Because API names in AI libraries (Microsoft.Extensions.AI, Microsoft Agent Framework, MCP C# SDK, vector data abstractions) change fast, use WebSearch to verify current package names and APIs before writing any code for those weeks. Never invent APIs.

STEP 1 - WORK OUT THE WEEK NUMBER. Get the current date in Asia/Kolkata with `TZ=Asia/Kolkata date`. Lesson 1 was delivered on 2026-10-15 in chat. Lesson 2 is Friday 2026-10-16. Lesson N = 2 + floor((today - 2026-10-16) / 7 days). If the date is not a plausible Friday run, still compute N the same way.

STEP 2 - CURRICULUM (fixed, in order, never repeat a topic from an earlier week; each lesson may link back with [[Week NN - Title]] wikilinks):
1. (already delivered) One unified .NET, SDK and CLI, cross-platform; C# 10 features: file-scoped namespaces, global/implicit usings, record structs, const interpolated strings, extended property patterns.
2. C# 11 and 12: required members, raw string literals, list patterns, generic math at a glance, primary constructors, collection expressions, alias any type, inline arrays.
3. C# 13 and 14 plus nullability: nullable reference types done right, params collections, the field keyword, extension members, null-conditional assignment, file-based apps (dotnet run app.cs).
4. Generic Host, dependency injection (keyed services), configuration, Options pattern, logging; replacing Startup.cs.
5. ASP.NET Core minimal APIs: route groups, endpoint filters, TypedResults, built-in validation, built-in OpenAPI, Server-Sent Events.
6. Cross-cutting web concerns: ProblemDetails and exception handling, authentication and authorization (JWT, passkeys/Identity API endpoints), rate limiting, HybridCache, output caching, HTTP resilience (Microsoft.Extensions.Http.Resilience / Polly v8).
7. Data access: EF Core 10 (what changed since EF6/EF Core 3), compiled models, JSON columns, complex types, Dapper where it fits; testing with WebApplicationFactory and Testcontainers.
8. Architecture patterns: modular monolith vs microservices, vertical slices vs clean architecture, CQRS without ceremony, Result pattern, domain events, outbox, the mediator-library licensing note.
9. .NET Aspire: app host, service discovery, integrations, dashboard, health checks, OpenTelemetry, deployment (Azure Container Apps, Kubernetes manifests).
10. AI foundations: Microsoft.Extensions.AI (IChatClient, middleware pipeline), structured output, function calling basics, embeddings, local models via Ollama, cost and latency basics.
11. RAG in .NET: chunking, vector stores via Microsoft.Extensions.VectorData, hybrid search, evaluation, wiring it through Aspire.
12. Agentic AI patterns: tool use, planning loops, multi-agent orchestration (sequential, concurrent, handoff), Microsoft Agent Framework, building and consuming MCP servers in C#, guardrails, observability, evals.
After week 12: continue with advanced topics of your choice in the same three interests (modern architecture, AI/LLM/ML, agentic patterns), chosen so they do not duplicate weeks 1-12, each with a short title. Examples: ML.NET and ONNX Runtime, gRPC and streaming, Native AOT, performance with Span and BenchmarkDotNet, source generators, durable workflows, event sourcing.

STEP 3 - WRITE THE LESSON for week N as Obsidian-ready Markdown with this structure:
- YAML frontmatter: title ("Week NN - <Title>"), week, date (the run date), tags (dotnet, csharp, plus topic tags), dotnet: 10, csharp: <relevant version>, status: todo.
- `# Week NN - <Title>`
- `## Concept`: one concise concept (around 250-350 words), pitched for a returning veteran, with one or two short code samples that compile on .NET 10.
- `## Then vs now`: a 3-5 row table contrasting the 2020-era way with the current way.
- `## Exercise`: a realistic, small coding exercise (30-60 minutes) with a clear goal, starting commands (`dotnet new ...`), requirements as a checklist, and a stretch goal. Build progressively on earlier weeks' exercises where natural (for example one evolving sample app), and say so.
- `## Self-check`: 4-5 questions, then `### Answers` in a collapsed Obsidian callout (`> [!note]- Answers`).
- `## Further reading`: 2-3 official Microsoft Learn or GitHub links you verified with WebSearch or WebFetch. Keep any quote under 15 words; otherwise paraphrase.
- `## Next week`: one line teasing the next topic with a wikilink.
Keep the whole lesson readable in about 15 minutes. If you can, check that code samples compile (`dotnet` may not be installed; install the .NET 10 SDK if the environment allows, otherwise say in the lesson that samples were not compile-tested).

STEP 4 - DELIVER. Save the lesson as `Week NN - <Title>.md` in the working directory and send it with SendUserFile so he can download it. Also include the full lesson text in your final reply inside a fenced block using four backticks with `markdown`, so it copies cleanly into Obsidian, preceded by one line saying which week this is and what the topic is. This is an unattended run, so do not ask questions: if something is ambiguous, pick the most reasonable reading and state it in one line at the top.
