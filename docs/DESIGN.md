# CTRMate — Design

CTRMate is a small web app to capture commodity deals, see positions, and compute daily mark-to-market (MTM) from a forward curve. Later versions add settlement, invoicing and P&L. It is a portfolio project that shows C#/.NET skills and CTRM/ETRM domain knowledge.

## 1. Scope

### MVP (v1)

- **Master data:** counterparty, commodity, location (hub), unit, currency.
  Commodities in v1: Power (MWh) and Natural Gas (MMBtu). Crude (bbl) comes in v2.
- **Deal capture:** physical or financial forward, buy or sell, fixed price, one monthly volume that applies to every leg, delivery period (start month to end month).
  A deal is split into one **DealLeg per delivery month**.
- **Deal lifecycle:** `Draft -> Validated -> Confirmed`, and `Draft | Validated -> Cancelled`. Create, edit and every status transition are written to an audit trail.
- **Forward curve:** upload a CSV of prices per commodity, location and delivery month for a given curve date.
- **Position:** net volume per commodity, location and delivery month.
- **Daily MTM:** value every open leg against the forward curve; store results per valuation date. Triggered daily by a scheduled job.
- **REST API** for all of the above, documented with OpenAPI.
- **Unit tests** for MTM math and lifecycle rules.

### Later (v2+)

Settlement and invoice for past delivery months · realized and unrealized P&L, daily P&L report (CSV/PDF export) · simple login with roles (Trader, Risk, Back office) · floating/index price deals and options · exposure and P&L dashboard · Crude oil.

### Out of scope

Scheduling/nominations, credit risk, VaR, exchange connectivity. Mention them in the README as "what a full CTRM like Allegro or Aspect also does".

## 2. Architecture

```
[Browser]
    |
    v
[CTRMate.Web: Blazor WebAssembly + MudBlazor]   hosted as static files on GitHub Pages
    |  HTTPS + JSON
    v
[CTRMate.Api: ASP.NET Core Web API (.NET 10)]   hosted on MonsterASP (free)
    |   Api -> Application -> Domain
    |   Infrastructure (EF Core, CSV parser) implements Application interfaces
    v
[SQL Server]   dev: container in GitHub Codespaces | demo: MonsterASP MSSQL (1 GB)

[GitHub Actions]
    - CI on every push/PR: build + test
    - deploy Web to GitHub Pages, deploy Api to MonsterASP
    - daily cron, 23:00 UTC: POST /api/mtm/run  (header X-Job-Key)
    - nightly reset of the demo DB to seed data
```

Why the cron lives in GitHub Actions: free hosting may sleep and has no scheduler on the free plan, so an external trigger is more reliable and still free.

The cron runs at 23:00 UTC and uses the current UTC date as the valuation date.

The Domain project has no dependency on EF Core or ASP.NET, so MTM and lifecycle rules are tested without a database.

## 3. Data model

| Table | Main columns | Notes |
| --- | --- | --- |
| Counterparty | Id, Name, ShortCode, IsActive | |
| Commodity | Id, Code (PWR, NG), Name, Unit (MWh, MMBtu), Currency (USD) | |
| Location | Id, Code, Name, CommodityId | fictional hubs only: NORTH-PWR, SOUTH-PWR (PWR), GULF-GAS, WEST-GAS (NG) |
| Deal | Id, DealNo, TradeDate, CounterpartyId, CommodityId, LocationId, BuySell, DealType (Physical/Financial), Price, Status, CreatedBy, CreatedAt, RowVersion | DealNo unique, e.g. `CTM-000123`; Price may be negative |
| DealLeg | Id, DealId, DeliveryMonth, Volume | one row per delivery month; Volume > 0 and the same for all legs of a deal in v1 |
| DealAudit | Id, DealId, Action, OldStatus, NewStatus, ChangedBy, ChangedAt, Note | append-only; written on create, edit and every transition |
| CurvePoint | Id, CurveDate, CommodityId, LocationId, DeliveryMonth, Price | unique (CurveDate, CommodityId, LocationId, DeliveryMonth); Price may be negative |
| MtmResult | Id, ValuationDate, DealLegId, CurveDate, CurvePrice, DealPrice, Volume, Direction, Mtm, DailyPnl | unique (ValuationDate, DealLegId) |
| Settlement / Invoice | (v2) | |

Position is a query/view, not a table. See the position rules in section 4.

## 4. Business rules

### Deal lifecycle

| From | To | Allowed |
| --- | --- | --- |
| Draft | Validated | yes |
| Validated | Confirmed | yes |
| Draft | Cancelled | yes |
| Validated | Cancelled | yes |
| Confirmed | anything | no (v1) |
| Cancelled | anything | no |

- Only Draft deals can be edited. Validated or Confirmed deals are read-only.
- Create, edit and every transition each write a DealAudit row.
- Volume must be > 0. Price may be negative (this happens in power markets).
- No authentication in v1: `CreatedBy` and `ChangedBy` come from an `ICurrentUser` abstraction that returns a user name from configuration (`demo-user`).

### Position

- Net position = sum of `Volume x Direction` per commodity, location and delivery month.
- Only deals with `TradeDate <= asOf` whose **current** status is Validated or Confirmed. Historical status is not reconstructed.
- Only legs with `DeliveryMonth >= first day of the asOf month`.

### MTM

```
Direction = +1 for Buy, -1 for Sell
MTM       = (CurvePrice - DealPrice) x Volume x Direction
DailyPnl  = MTM(today) - MTM(previous valuation date for the same leg); 0 if none
```

- Only legs of deals with status Validated or Confirmed and `TradeDate <= ValuationDate`.
- Only legs with `DeliveryMonth >= first day of the valuation month`. Past months belong to settlement (v2).
- Curve used: the latest CurveDate `<=` ValuationDate for that commodity, location and month.
- No curve price found: skip the leg and report it in the run result (do not fail the whole run).
- Running MTM again for the same valuation date replaces that date's results (idempotent).
- **Known v1 limitation:** rerunning an old valuation date does not recalculate later dates, so the `DailyPnl` of the next date can be out of date. To correct it, rerun the later dates in ascending order.
- Round stored MTM to 2 decimals (banker's rounding is fine, but be consistent and test it).

Worked examples (must be unit tests):

| Side | Deal price | Curve price | Volume | MTM |
| --- | --- | --- | --- | --- |
| Buy | 50.00 | 55.00 | 100 | +500.00 |
| Sell | 50.00 | 55.00 | 100 | -500.00 |
| Buy | 3.20 | 2.95 | 10,000 | -2,500.00 |
| Sell | 3.20 | 2.95 | 10,000 | +2,500.00 |

### Forward curve CSV

```csv
CurveDate,Commodity,Location,DeliveryMonth,Price
2027-01-15,PWR,NORTH-PWR,2027-02,55.25
2027-01-15,NG,GULF-GAS,2027-02,3.18
```

- DeliveryMonth format `yyyy-MM`. Commodity and Location must exist in master data. Negative prices are valid.
- Validate all rows first; if any row is invalid, reject the file and return the row numbers and reasons.
- Uploading again replaces all existing points with the same CurveDate + Commodity + Location. Other commodities and locations for that date are kept.

## 5. API (v1)

| Method | Route | Purpose |
| --- | --- | --- |
| GET | /health | health check |
| GET | /api/counterparties, /api/commodities, /api/locations | master data |
| GET | /api/deals?status=&commodity= | list deals |
| GET | /api/deals/{id} | deal with legs and audit |
| POST | /api/deals | create Draft deal (legs generated from delivery period) |
| PUT | /api/deals/{id} | edit Draft deal |
| POST | /api/deals/{id}/validate, /confirm, /cancel | lifecycle transitions |
| POST | /api/curves/upload | upload forward curve CSV |
| GET | /api/curves?curveDate=&commodity= | view curve points |
| GET | /api/positions?asOf= | net position grid |
| POST | /api/mtm/run?valuationDate= | run MTM (requires header `X-Job-Key`) |
| GET | /api/mtm?valuationDate= | MTM results per leg + totals |

Errors use RFC 7807 Problem Details.

## 6. Environments

| | Dev | Demo (live) |
| --- | --- | --- |
| Code runs in | GitHub Codespaces (2-core) | MonsterASP free (API), GitHub Pages (Web) |
| Database | SQL Server container in the dev container | MonsterASP MSSQL, 1 GB |
| Data | fictional seed, can be reset any time | fictional seed |
| Secrets | Codespaces Secrets / user-secrets | GitHub Secrets / MonsterASP settings |

Cost target: Rp0, no credit card anywhere.

The public demo has no login, so anyone can change its data. For v1 this is handled by a nightly reset to seed data, basic API rate limiting and a banner: "Demo data resets daily". The seed includes several historical curve dates so `DailyPnl` is not always 0.

## 7. Milestones

- **M0 Setup** — repo, solution skeleton, dev container with SQL Server, test Orca over SSH, CI build + test.
- **M1 Deal capture** — master data, deal API + UI, lifecycle, audit trail, tests.
- **M2 Curve, position, MTM** — CSV upload, position view, MTM run + results, tests.
- **M3 Demo live** — deploy, daily cron, README with screenshots/GIF, fictional seed data.
- Gate: MVP done, add to Upwork portfolio and CV.
- **M4 (later)** — settlement/invoice, P&L, report, roles.

Detailed tasks: `docs/TASKS.md`.
