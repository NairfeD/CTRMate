# CTRMate — Tasks

Do one task at a time. Each task ends with `dotnet build` and `dotnet test` green and a commit.
Tick `[x]` when done. Rules: `AGENTS.md`. Specs: `docs/DESIGN.md`.

## M0 — Setup

- [x] **M0-0 Orca over SSH (manual).** Test Orca over SSH. Done by the repo owner, not by an agent.

- [x] **M0-1 Solution skeleton.** Create `CTRMate.slnx` with the projects listed in `AGENTS.md` (Domain, Application, Infrastructure, Api, Web, Domain.Tests, Application.Tests), project references in the right direction, `Directory.Build.props` (net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors), `.editorconfig`, `.gitignore` for .NET. One placeholder test per test project that passes. Record the agreed design decisions in the docs.
  Done when: `dotnet build` and `dotnet test` pass.

- [x] **M0-2 Dev container.** Add `.devcontainer/devcontainer.json` + `docker-compose.yml`: an `app` service on the official .NET 10 dev container image and a `db` service on the official SQL Server Linux image (use the 2025 tag if it exists, otherwise 2022; check the image tag before using it). SA password from an env var with a dev-only default, forward ports for API, Web and 1433, `postCreateCommand: dotnet restore`, install `dotnet-ef` as a tool. Add the C# Dev Kit and SQL Server (mssql) VS Code extensions.
  Done when: a fresh Codespace builds the solution and can connect to SQL Server.

- [x] **M0-3 Database wiring + health.** Add `CtrmDbContext` in Infrastructure, register it in Api from configuration key `ConnectionStrings:Ctrm` (value from env var / user-secrets, placeholder in appsettings). Add `GET /health` that also checks the DB. Create the first (empty) migration.
  Done when: `dotnet ef database update` works in the Codespace and `/health` returns healthy.

- [x] **M0-4 CI.** GitHub Actions workflow `ci.yml`: on push and pull request, setup .NET 10, restore, build, test.
  Done when: the workflow is green on GitHub.

- [ ] **M0-5 README skeleton.** Title, one-line description, tech stack, "how to run in Codespaces", disclaimer that all data is fictional and this is not affiliated with any vendor.

## M1 — Deal capture

- [ ] **M1-1 Domain model.** Entities and enums in Domain: Counterparty, Commodity, Location, Deal, DealLeg, DealAudit, `BuySell`, `DealType`, `DealStatus`. Deal factory that generates one DealLeg per month from a delivery period. One monthly volume applies to every leg. Volume must be > 0; negative prices are allowed. Unit tests for leg generation (e.g. Feb–Apr 2027 = 3 legs, first day of month) and for these rules.

- [ ] **M1-2 Lifecycle rules.** Transition methods on Deal (`Validate`, `Confirm`, `Cancel`) enforcing the table in DESIGN §4, editing allowed only in Draft, create, edit and each transition return/create an audit entry. Unit tests for every allowed and every forbidden transition, and for the audit entries.

- [ ] **M1-3 Persistence + seed.** EF configurations (keys, unique indexes, decimal precision 18,4 for price and volume, RowVersion), migration, and seed data: 3 counterparties, PWR and NG commodities, 2 locations each (NORTH-PWR, SOUTH-PWR, GULF-GAS, WEST-GAS), 5 sample deals in mixed statuses. Fictional names only.

- [ ] **M1-4 Deal API.** Endpoints from DESIGN §5 for master data and deals (list, get, create, edit, validate, confirm, cancel). Request validation, Problem Details on errors, 409 on illegal transitions. Add `ICurrentUser`, returning `demo-user` from configuration, for `CreatedBy`/`ChangedBy`. Application-layer tests for create and transitions.

- [ ] **M1-5 Deal UI.** Blazor + MudBlazor: deal list (filter by status and commodity), create/edit form (Draft only), deal detail with legs and audit trail, action buttons that follow the lifecycle. API base URL from configuration.

## M2 — Curve, position, MTM

- [ ] **M2-1 Curve upload.** CurvePoint entity + migration, CSV parser with CsvHelper following DESIGN §4 (validate all rows, reject with row errors, allow negative prices, replace same CurveDate + Commodity + Location). `POST /api/curves/upload`, `GET /api/curves`. Add `samples/forward-curve-sample.csv` (2 curve dates, both commodities, 12 months). Extend the seed data with several historical curve dates so DailyPnl is not always 0. Tests for parsing and validation errors.

- [ ] **M2-2 Position.** `GET /api/positions?asOf=` returning net volume per commodity, location, delivery month (current status Validated or Confirmed, `TradeDate <= asOf`, `DeliveryMonth >=` month of asOf). Tests with a buy and a sell netting out, a deal traded after asOf and a past delivery month.

- [ ] **M2-3 MTM calculator.** Pure function in Domain implementing DESIGN §4 (direction, curve selection, skip rules, rounding). Unit tests for the four worked examples plus: past month excluded, Draft deal excluded, deal traded after the valuation date excluded, negative prices, missing curve skipped.

- [ ] **M2-4 MTM run.** MtmResult entity + migration. `POST /api/mtm/run?valuationDate=` (requires header `X-Job-Key` matching config `Jobs:Key`; 401 otherwise), idempotent per valuation date (later dates are not recalculated, see DESIGN §4), computes DailyPnl, returns counts (valued, skipped with reasons). `GET /api/mtm?valuationDate=` with per-leg rows and totals by commodity.

- [ ] **M2-5 Curve, position and MTM UI.** Pages: curve upload (show row errors), position grid, MTM results with totals and a date picker.

## M3 — Demo live

- [ ] **M3-1 Deploy API.** Publish the Api to MonsterASP free hosting. Connection string and job key set in MonsterASP settings, never in the repo. CORS allows the GitHub Pages origin only. Add basic rate limiting. Run migrations + seed on the demo DB. Document the deploy steps in `docs/DEPLOY.md` (manual steps are fine if automatic deploy is not available on the free plan).

- [ ] **M3-2 Deploy Web.** Workflow `pages.yml` publishing CTRMate.Web to GitHub Pages: correct `<base href>` for the repo path, `404.html` fallback for client-side routing, `.nojekyll`. Show a banner: "Demo data resets daily".

- [ ] **M3-3 Daily MTM cron.** Workflow `mtm-daily.yml` daily at 23:00 UTC (plus manual `workflow_dispatch`) calling `POST /api/mtm/run` for the current UTC date with `X-Job-Key` from GitHub Secrets. Fail the workflow if the API returns an error.

- [ ] **M3-4 Nightly demo reset.** Reset the demo DB to seed data every night.
  After the reset, rerun MTM for the seeded curve dates in ascending order, then for the current UTC date, so MTM history and DailyPnl are rebuilt.
  Decide before starting: how the reset is triggered.

- [ ] **M3-5 README polish.** Live demo link, screenshots/GIF, architecture diagram (Mermaid), short domain explainer (deal -> legs -> position -> MTM), "what a full CTRM also does", how to run locally/in Codespaces.

## M4 — Later (do not start yet)

Settlement and invoice · realized/unrealized P&L · P&L report export · roles · Crude oil · dashboard.
