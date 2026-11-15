# Separation of Concerns (SoC)

> Each project, folder, class, and method addresses one concern. Things that change for different reasons live apart.

## Dependency rule

Business logic must not depend on I/O, frameworks, or UI. **Dependencies point inward, toward the domain.**

Default layout for C# solutions. If the solution already uses a different structure (e.g. vertical slices), follow it and still keep the dependency rule.

```
src/
  <App>.Domain/          entities, value objects, domain events, invariants. References nothing.
  <App>.Application/     use cases (commands/queries), ports (interfaces), DTOs, validators. References Domain.
  <App>.Infrastructure/  EF Core, HTTP clients, file system, email, clock. Implements Application ports.
  <App>.Api/             endpoints, middleware, composition root (Program.cs). References Application + Infrastructure.
tests/
  <App>.<Layer>.Tests/   mirrors src/
```

- Enforce the rule with **project references** (compile-time). Optionally add architecture tests (NetArchTest / ArchUnitNET).
- `Application` must never reference `Infrastructure` or `Api`. `Domain` references nothing outside the BCL.

## What goes where

| Concern | Lives in | Never in |
|---|---|---|
| Business rules, invariants | Domain | Endpoints, EF configurations, UI |
| Use-case orchestration | Application handlers/services | Endpoints, Domain entities |
| Persistence (EF Core, SQL) | Infrastructure | Domain, Api |
| External APIs, email, files | Infrastructure (behind an Application port) | Domain, Application |
| HTTP concerns (routing, status codes, auth attributes) | Api | Application, Domain |
| DI wiring | Composition root (`Program.cs` + per-layer `AddXxx(this IServiceCollection)` extensions) | Business code |
| Cross-cutting (logging, validation, exception handling, caching, transactions) | Middleware, filters, pipeline behaviors, decorators | Copy-pasted into each method |

## Rules

1. **Thin entry points.** An endpoint parses input, calls one use case, and maps the result to HTTP. It contains no business logic and no `DbContext`.
2. **Pure domain.** No `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore.*`, `HttpClient`, or file I/O in Domain. Configure EF mapping with Fluent API in Infrastructure, not with attributes on entities.
3. **Separate models per boundary.** Request/response DTOs, domain entities, and persistence models are distinct types when their shapes or reasons for change differ. Never return EF entities from an endpoint.
4. **Push I/O to the edges.** Time (`TimeProvider`), randomness, file system, network, and environment are injected abstractions, never static calls such as `DateTime.Now` inside business logic.
5. **Handle cross-cutting concerns once.** No per-method `try/catch` + log blocks. Use global exception-handling middleware and pipeline behaviors.
6. **Command/query separation.** A method either changes state or returns data. Exception: a create operation may return the new ID.
7. **One level of abstraction per method.** Don't mix orchestration with low-level detail. Extract the detail into a well-named method or class.
8. **Keep non-code artifacts apart too.** Config goes in config files and scripts in `scripts/`. Docs follow [file-placement.md](file-placement.md): agent zone vs human docs.

## Red flags

- `DbContext`, `HttpClient`, or `IConfiguration` injected into an endpoint/controller
- `using Microsoft.EntityFrameworkCore;` or `using Microsoft.AspNetCore.*;` in Domain or Application
- An endpoint method longer than one screen
- Repeated `try { ... } catch (Exception ex) { _logger.LogError(...) }` blocks
- An EF entity type in an API response
- `DateTime.Now` / `DateTime.UtcNow` / `Guid.NewGuid()` in logic that needs testing

## Further reading

- [Clean Architecture: What is Clean Architecture?](https://dometrain.com/take/course/getting-started-clean-architecture-in-dotnet-2731988/what-is-clean-architecture-54128002/)
- [Clean Architecture: Layered Architecture](https://dometrain.com/take/course/getting-started-clean-architecture-in-dotnet-2731988/layered-architecture-54128000/)
- [Modular Monoliths: Refactoring to Clean Architecture](https://dometrain.com/take/course/deep-dive-modular-monoliths-in-dotnet-2732497/refactoring-to-clean-architecture-54141149/) (ArchUnitNET + pipeline behaviors for cross-cutting concerns)
