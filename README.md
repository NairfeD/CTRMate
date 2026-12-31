# CTRMate

A small, open-source CTRM (Commodity Trading and Risk Management) demo: capture power and gas deals, see net positions, and value them daily against a forward curve (mark-to-market).

[![CI](https://github.com/NairfeD/CTRMate/actions/workflows/ci.yml/badge.svg)](https://github.com/NairfeD/CTRMate/actions/workflows/ci.yml)

> **Status:** work in progress. See [`docs/TASKS.md`](docs/TASKS.md) for what is done and what is next.

## What it does (v1 scope)

- **Deal capture:** buy/sell deals for Power and Natural Gas, split into one leg per delivery month.
- **Deal lifecycle:** Draft → Validated → Confirmed (or Cancelled), with an audit trail.
- **Forward curve upload:** CSV upload of prices per commodity, location and month.
- **Positions:** net long/short volume per commodity, location and delivery month.
- **Daily MTM:** mark-to-market valuation per deal leg, with daily P&L change.

Details: [`docs/DESIGN.md`](docs/DESIGN.md).

## Tech stack

| Layer | Technology |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API, clean architecture |
| Frontend | Blazor WebAssembly + MudBlazor |
| Data | EF Core 10 + SQL Server |
| Tests | xUnit + FluentAssertions |
| CI/CD | GitHub Actions |
| Dev environment | GitHub Codespaces (dev container with SQL Server) |

## Project layout

```
src/
  CTRMate.Domain/          entities and domain rules (no framework dependencies)
  CTRMate.Application/     use cases, DTOs, interfaces
  CTRMate.Infrastructure/  EF Core, migrations, CSV parsing
  CTRMate.Api/             HTTP API
  CTRMate.Web/             Blazor WebAssembly UI
tests/
  CTRMate.Domain.Tests/
  CTRMate.Application.Tests/
```

## Run it in GitHub Codespaces

1. On this repository, click **Code → Codespaces → Create codespace on main**.
2. Wait until the dev container is ready. It starts SQL Server and runs `dotnet restore` for you.
3. In the Codespace terminal:

   ```bash
   dotnet build
   dotnet test
   dotnet ef database update -p src/CTRMate.Infrastructure -s src/CTRMate.Api
   dotnet run --project src/CTRMate.Api
   ```

4. Open the forwarded API port and go to `/health`. It returns `Healthy` when the database is reachable.

The connection string comes from the `ConnectionStrings__Ctrm` environment variable set by the dev container. Never put real connection strings in `appsettings.json`.

## Disclaimer

- All data in this project (counterparties, deals, prices, locations) is **fictional**.
- CTRMate is a personal portfolio project. It is **not affiliated with, endorsed by, or based on** any commercial CTRM/ETRM vendor or product.
- It is not intended for real trading or risk decisions.

## License

[MIT](LICENSE)
