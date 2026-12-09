# AGENTS.md

.NET 10 / Blazor Server scaffold laid out as a layered (Clean Architecture) solution. Most files are still template stubs (`Class1.cs`), so keep new code in the layer where it belongs.

## Layout

- `src/HNCApp.Domain` — no project references; entities/value types only.
- `src/HNCApp.Application` — references Domain; use cases/interfaces.
- `src/HNCApp.Infrastructure` — references Application + Domain; service implementations.
- `src/HNCApp.Web` — Blazor Server host, references Application + Infrastructure.
- Dependency direction is one-way: Web → Infrastructure → Application → Domain. Never reference Web or Infrastructure from Domain/Application.
- `test/` is empty; there is no test project yet. Don't claim tests exist or run test commands until one is added.

## Commands

```powershell
dotnet build HNCApp.slnx
dotnet run --project src/HNCApp.Web
dotnet build src/HNCApp.Web/HNCApp.Web.csproj
```

- The solution file is `HNCApp.slnx` (not `.sln`); `dotnet build` at the repo root uses it.
- Requires the .NET 10 SDK (verified with 10.0.403). All projects target `net10.0` with nullable + implicit usings enabled.
- Dev URLs come from `src/HNCApp.Web/Properties/launchSettings.json`: http `localhost:5121`, https `localhost:7213` (Development env).

## Blazor conventions

- Interactive rendering is opt-in per page with `@rendermode InteractiveServer` (see `Components/Pages/Counter.razor`); nothing is globally interactive.
- Host wiring lives in `src/HNCApp.Web/Program.cs`: `AddInteractiveServerComponents`, `MapStaticAssets`, `MapRazorComponents<App>().AddInteractiveServerRenderMode()`, `UseAntiforgery`.
- Pages go in `Components/Pages`, shared UI in `Components/Layout`; `_Imports.razor` holds shared `@using`s.
- Static assets use the `Assets[...]` helper in `App.razor`; add CSS there, not with raw paths.
- Bootstrap and Blazor framework files are vendored under `wwwroot/lib` / loaded via `_framework`; don't hand-edit vendored files.
