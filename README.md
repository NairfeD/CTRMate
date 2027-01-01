# CTRMate

A small, open-source CTRM (Commodity Trading and Risk Management) demo: capture power and gas deals, see net positions, and value them daily against a forward curve (mark-to-market).

[![CI](https://github.com/NairfeD/CTRMate/actions/workflows/ci.yml/badge.svg)](https://github.com/NairfeD/CTRMate/actions/workflows/ci.yml)

**Live demo:** https://nairfed.github.io/CTRMate/ (data is fictional and resets every night)

> **Status:** v1 feature-complete. See [`docs/TASKS.md`](docs/TASKS.md) and [`docs/DEPLOY.md`](docs/DEPLOY.md).

| Deals | Deal detail + audit |
|---|---|
| ![Deal list](docs/images/list.png) | ![Deal detail](docs/images/detail.png) |
| **Positions** | **Mark-to-market** |
| ![Positions](docs/images/positions.png) | ![MTM](docs/images/mtm.png) |

## What it does (v1 scope)

- **Deal capture:** buy/sell deals for Power and Natural Gas, split into one leg per delivery month.
- **Deal lifecycle:** Draft → Validated → Confirmed (or Cancelled), with an audit trail.
- **Forward curve upload:** CSV upload of prices per commodity, location and month.
- **Positions:** net long/short volume per commodity, location and delivery month.
- **Daily MTM:** mark-to-market valuation per deal leg, with daily P&L change.

Details: [`docs/DESIGN.md`](docs/DESIGN.md).

## How the numbers flow

1. A **deal** says: buy or sell, which commodity, where (hub), how much per month, at what price, for which months.
2. It is split into **legs**, one per delivery month. A Feb–Apr deal has 3 legs.
3. **Position** adds up the live legs (Validated or Confirmed): buys count +, sells count −, per commodity, hub and month.
4. **MTM** compares each leg with today's forward curve: `(curve price − deal price) × volume × (+1 buy / −1 sell)`.
   **Daily P&L** is today's MTM minus yesterday's.

Example: buy 10 MW at 50, curve 55 → MTM = (55 − 50) × 10 × 1 = **+50**.

## Architecture

```mermaid
flowchart LR
  U[Browser] --> W[Blazor WASM<br/>GitHub Pages]
  W -- HTTPS JSON --> A[ASP.NET Core API<br/>MonsterASP]
  A --> D[(SQL Server)]
  G[GitHub Actions cron] -- X-Job-Key --> A
  subgraph API
    A --> App[Application<br/>services]
    App --> Dom[Domain<br/>rules]
    App --> Inf[Infrastructure<br/>EF Core]
  end
```

## What a full CTRM also does (out of scope here)

Scheduling and nominations, settlement and invoicing, credit limits, VaR and other risk measures,
options and complex pricing (index, formula), exchange and broker connectivity, regulatory reporting,
and user roles with approvals.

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
   dotnet run --project src/CTRMate.Api        # migrates and seeds demo data in Development
   dotnet run --project src/CTRMate.Web        # in a second terminal
   ```

4. Open the forwarded Web port (5181). The API runs on 5080; `/health` returns `Healthy` when the database is reachable.

The connection string comes from the `ConnectionStrings__Ctrm` environment variable set by the dev container. Never put real connection strings in `appsettings.json`.

## Disclaimer

- All data in this project (counterparties, deals, prices, locations) is **fictional**.
- CTRMate is a personal portfolio project. It is **not affiliated with, endorsed by, or based on** any commercial CTRM/ETRM vendor or product.
- It is not intended for real trading or risk decisions.

## License

[MIT](LICENSE)
