# Deploying the CTRMate demo (free, no credit card)

| Part | Where | How it gets there |
|---|---|---|
| API + database | MonsterASP free plan (`*.runasp.net`, MSSQL 1 GB) | `deploy-api.yml` (Web Deploy), run by hand |
| Web (Blazor WASM) | GitHub Pages (`https://<user>.github.io/CTRMate/`) | `pages.yml`, on every push to `main` |
| Daily MTM | GitHub Actions cron 23:00 UTC | `mtm-daily.yml` |
| Nightly demo reset | GitHub Actions cron 22:30 UTC | `demo-reset.yml` |

Secrets never go in the repo. They live in MonsterASP environment variables and GitHub Secrets.

## 1. MonsterASP (one time)

1. Sign up at https://www.monsterasp.net (free plan, no card).
2. Create a **website** and note its address, e.g. `https://ctrmate.runasp.net/`.
3. Create an **MSSQL database** and note server, database name, user and password.
4. Free sites start on plain HTTP. Ask support (ticket) to enable **HTTPS** for the site.
   GitHub Pages is HTTPS, so browsers block calls to an HTTP-only API.
5. Website → **Scripting → Environment variables**, add:

| Name | Value |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__Ctrm` | `Server=<server>;Database=<db>;User Id=<user>;Password=<password>;TrustServerCertificate=True` |
| `Jobs__Key` | a long random string (keep it, step 2 needs it) |
| `Cors__AllowedOrigins__0` | `https://<user>.github.io` |
| `Database__MigrateAndSeedOnStartup` | `true` |

   Then **Restart application**.
6. Website → **Deploy → Visual Studio access**: enable **WebDeploy** and note the site name
   (`siteXXXX`), server (`https://siteXXXX.siteasp.net:8172`), user and password.

## 2. GitHub (one time)

Repo → **Settings → Secrets and variables → Actions**.

Secrets:

| Name | Value |
|---|---|
| `MONSTERASP_WEBSITE_NAME` | `siteXXXX` |
| `MONSTERASP_SERVER` | `https://siteXXXX.siteasp.net:8172` |
| `MONSTERASP_USERNAME` | WebDeploy user |
| `MONSTERASP_PASSWORD` | WebDeploy password |
| `CTRMATE_JOB_KEY` | same value as `Jobs__Key` |

Variables:

| Name | Value |
|---|---|
| `API_BASE_URL` | `https://ctrmate.runasp.net/` (with the trailing slash) |

Repo → **Settings → Pages → Source: GitHub Actions**.

## 3. First deploy

1. Actions → **Deploy API to MonsterASP** → Run workflow. It tests, publishes and checks `/health`.
   On first start the API migrates the database and loads the demo seed.
2. Actions → **Deploy Web to GitHub Pages** → Run workflow (it also runs on each push to `main`).
3. Actions → **Nightly demo reset** → Run workflow once, so MTM history exists straight away.
4. Open `https://<user>.github.io/CTRMate/`.

## Fallback: FTP

If WebDeploy is not available on the free plan: run
`dotnet publish src/CTRMate.Api -c Release -o publish -r win-x86 --self-contained false`,
then upload the `publish` folder into `wwwroot` with the FTP details from
**Deploy → FTP / SFTP access** (stop the site first, start it after).

## Protection on the public demo

- No login in v1. Writes are limited to 20 per minute per IP, reads to 120 (HTTP 429 above that).
- `POST /api/mtm/run` and `POST /api/admin/reset-demo` need the `X-Job-Key` header.
- The reset wipes all data every night and reloads the fictional seed, then reruns MTM for the
  seeded curve dates (oldest first) and today, so Daily P&L is not zero.
