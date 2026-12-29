# AGENTS.md — CTRMate

Rules for any AI coding agent working in this repository. Read this file first, then `docs/DESIGN.md`, then `docs/TASKS.md`.

## What this project is

CTRMate is a small, open-source CTRM (Commodity Trading and Risk Management) demo app.
It is a **portfolio project**: it must be small, correct in the trading domain, and easy for a reviewer to read.
It is not a product. Do not add features that are not in `docs/TASKS.md`.

## Tech stack (do not change without asking)

- .NET 10 (LTS), C#, nullable reference types enabled
- Backend: ASP.NET Core Web API, clean architecture
- Frontend: Blazor WebAssembly + MudBlazor
- Data: EF Core 10 + SQL Server (migrations, code-first)
- Tests: xUnit + FluentAssertions 7.x (do not upgrade to 8+: it needs a paid licence for commercial use)
- CSV parsing: CsvHelper
- API docs: OpenAPI (built-in) + Scalar or Swagger UI
- CI/CD: GitHub Actions
- Dev environment: GitHub Codespaces dev container (.NET 10 SDK + SQL Server container)

Adding any other NuGet package: ask first, and say why.

## Solution layout

```
CTRMate.slnx
Directory.Build.props          # net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors
.devcontainer/                 # devcontainer.json + docker-compose.yml (app + mssql)
src/
  CTRMate.Domain/              # entities, enums, value objects, domain rules. NO references to EF Core or ASP.NET
  CTRMate.Application/         # use cases, DTOs, interfaces (repositories, clock). References Domain only
  CTRMate.Infrastructure/      # EF Core DbContext, configurations, migrations, CSV parser, repositories
  CTRMate.Api/                 # controllers/minimal APIs, DI setup, OpenAPI, CORS
  CTRMate.Web/                 # Blazor WebAssembly + MudBlazor
tests/
  CTRMate.Domain.Tests/
  CTRMate.Application.Tests/
samples/
  forward-curve-sample.csv
docs/
  DESIGN.md
  TASKS.md
```

Dependency direction: Api -> Application -> Domain; Infrastructure -> Application + Domain. Domain depends on nothing.
Api also references Infrastructure, only to register it in DI. Web references no other project; it talks to the Api over HTTP.

## Commands

```bash
dotnet restore
dotnet build
dotnet test
dotnet ef migrations add <Name> -p src/CTRMate.Infrastructure -s src/CTRMate.Api
dotnet ef database update -p src/CTRMate.Infrastructure -s src/CTRMate.Api
dotnet run --project src/CTRMate.Api
dotnet run --project src/CTRMate.Web
```

Before you say a task is done: `dotnet build` and `dotnet test` must both pass with zero warnings.

## How to work

1. Do **one task from `docs/TASKS.md` at a time** (e.g. "M1-2"). Do not start the next task unless asked.
2. Before coding, write a short plan (files you will create or change). Then code.
3. Change only files needed for the task. No drive-by refactors.
4. Every domain rule gets a unit test (especially MTM math and deal lifecycle).
5. When the spec is unclear, stop and ask. Do not invent business rules.
6. When finished, tick the task in `docs/TASKS.md` and suggest a commit message.

## Code style

- English for code, comments, commit messages, README.
- `decimal` for all money, price and volume values. Never `double`/`float`.
- Dates: `DateOnly` for trade date, curve date, valuation date; delivery month stored as the first day of the month (`DateOnly`, day = 1).
- Async all the way for I/O. Pass `CancellationToken`.
- Keep controllers/endpoints thin; logic lives in Application/Domain.
- Use an `IClock` abstraction instead of `DateTime.Now` in logic.
- Use an `ICurrentUser` abstraction for `CreatedBy`/`ChangedBy`; never hard-code a user name in logic.
- Commit messages: `M1-2: add deal lifecycle state machine`.

## Hard rules

- **Never commit secrets.** Connection strings and keys come from environment variables, `dotnet user-secrets`, or GitHub/Codespaces Secrets. `appsettings.json` contains only placeholders.
- **Fictional data only.** No real company names, no real client data, no copied table structures from Allegro, Aspect or any vendor. Use names like "Acme Energy", "Northwind Power", "Contoso Gas".
- Do not add authentication, settlement, invoicing or P&L reports until their tasks exist (they are v2).
- Do not delete or rewrite migrations that were already committed; add a new one.
