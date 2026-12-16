# BoHolidayCalc

Holiday time-balance system for the 3rd-semester exam (Business Esbjerg case). The system tracks holiday **time (hours)** only — no money/payouts.

## Live deployment (S2-8)

- **Frontend (Render Static Site):** https://holidaycalc.onrender.com
- **API (Render Docker Web Service):** https://holidaycalcboexam.onrender.com
- **Health:** https://holidaycalcboexam.onrender.com/health
- **Database:** Neon Postgres (external managed DB, SSL required)

Demo logins (password `ChangeMe123!`):
- `employee@businessesbjerg.com` (Employee)
- `accountant@businessesbjerg.com` (Accountant)
- `owner@businessesbjerg.com` (SystemOwner)

## Status

Sprint 2 complete for exam gates: walking skeleton + request/cancellation/transfer/schedule-conversion/expiry-rules/obstacles flows, auth/role checks, integration + E2E smoke tests, CI, and cloud deploy (Render + Neon).

## Stack

- **Frontend:** React + TypeScript + Vite (`BoCalcFrontend/BoHolidayCalc`)
- **Backend:** ASP.NET Core Web API (.NET 9) (`BoHolidayCalcAPI/BoHolidayCalcAPI.API`)
- **Service layer:** `BoHolidayCalcService/BoHolidayCalcService.service`
- **Repo/data layer:** `BoHolidayCalcRepo/BoHolidayCalcRepo.repo` (Linq2DB + Npgsql)
- **Database:** PostgreSQL (Neon in deploy, Docker locally)
- **Migrations:** FluentMigrator (auto-applied on API startup)
- **Tests:** xUnit (unit + integration), Playwright (E2E smoke)
- **CI:** GitHub Actions (`.github/workflows/ci.yml`)

## Repository structure

- `BoHolidayCalcAPI/BoHolidayCalcAPI.API/` — API endpoints, auth, startup
- `BoHolidayCalcService/BoHolidayCalcService.service/` — business rules/engine/services
- `BoHolidayCalcRepo/BoHolidayCalcRepo.repo/` — entities, repositories, migrations
- `BoHolidayCalcTests/` — unit + integration tests
- `BoCalcFrontend/BoHolidayCalc/` — React SPA
- `docs/board/` — board screenshots (to be added)

## Run locally

### Prerequisites
- .NET 9 SDK
- Node.js + npm
- Docker (for local Postgres)

### 1) Database (local)
```powershell
docker compose up -d
```
PostgreSQL is exposed on `localhost:5433` (to avoid conflicts with local 5432).
Migrations are applied automatically when the API starts.

### 2) Backend
```powershell
dotnet build BoHolidayCalc.sln
dotnet run --project BoHolidayCalcAPI/BoHolidayCalcAPI.API/BoHolidayCalcAPI.API.csproj --launch-profile http
```
API (dev): http://localhost:5234  
OpenAPI (dev): http://localhost:5234/openapi/v1.json

### 3) Frontend
```powershell
cd BoCalcFrontend/BoHolidayCalc
npm install
npm run dev
```
Frontend (dev): http://localhost:5173

The frontend uses a generated API client (`src/api/api.ts`).
Regenerate while API is running:
```powershell
npm run generate:api
```

## Configuration / secrets (no secrets in git)

### API
Set via user-secrets or environment variables (never commit real values):

| Key | Purpose | Example / note |
|---|---|---|
| `ConnectionStrings__Default` | PostgreSQL connection string | Local Docker: `Host=localhost;Port=5433;Database=boholidaycalc;Username=boholidaycalc;Password=boholidaycalc` |
| `Jwt__Key` | JWT signing key (secret) | use a long random value in deploy |
| `Jwt__Issuer` | JWT issuer | `BoHolidayCalc` |
| `Jwt__Audience` | JWT audience | `BoHolidayCalcClient` |
| `Cors__AllowedOrigins` | Allowed frontend origins (comma-separated) | local: `http://localhost:5173,http://localhost:5174` |

> Neon note: use **Npgsql key-value** connection string format (`Host=...;Database=...;Username=...;Password=...;SSL Mode=Require`), not `postgresql://...` URI (Npgsql 8.0.3 parsing issue).

### Frontend
`BoCalcFrontend/BoHolidayCalc/.env` (see `.env.example`):

| Key | Purpose |
|---|---|
| `VITE_API_BASE_URL` | API base URL (baked in at build time) |

## Deploy (Render + Neon)

- **DB:** Neon Postgres (migrations auto-applied on API startup; seed demo data on startup).
- **API (Render Docker Web Service):** root Dockerfile, health check `/health`, env vars above (`ConnectionStrings__Default` points to Neon, `Cors__AllowedOrigins` = frontend URL).
- **Frontend (Render Static Site):** root `BoCalcFrontend/BoHolidayCalc`, build `npm ci && npm run build`, publish `dist`, `VITE_API_BASE_URL` = API URL.
- SPA routing handled by `BoCalcFrontend/BoHolidayCalc/public/_redirects`.

See `render.yaml` and `.env.example` for deploy placeholders.

## Security / authorization (summary)

- Auth: JWT bearer (`POST /auth/login`, `GET /auth/me`), no public registration.
- Roles: `Employee`, `Accountant`, `SystemOwner` (owner/accountant are also employees in demo data).
- Policy model:
  - Employee endpoints require authenticated employee role.
  - Accountant endpoints require `Accountant` or `SystemOwner` (management actions).
  - Owner-only endpoints require `SystemOwner`.
- Resource rules: employees can access own balance/requests/projection/ledger/cancel flow; accountant/owner can access employee-specific management endpoints.
- DB-level constraints include single active accountant/owner (partial unique indexes).
- CORS is restricted to configured origins.
- No secrets committed; deploy secrets are set in Render/Neon.

## Test strategy

### Unit tests (xUnit)
Covers pure engine/rule logic (accrual, day-cost, eligibility, debt/cap, schedule conversion, projection, transfer rules, etc.).

Run:
```powershell
dotnet test BoHolidayCalcTests/BoHolidayCalcTests.csproj --filter "Category!=Integration" -c Release
```

### Integration tests (xUnit + real Postgres)
Covers DB-backed service flows and API auth negatives (request lifecycle, cancellation, transfer, schedule conversion, expiry/rules, obstacles, authorization negatives, one-active accountant/owner constraint).

Run (requires Postgres, default `localhost:5433` or `HOLIDAYCALC_DB` env var):
```powershell
dotnet test BoHolidayCalcTests/BoHolidayCalcTests.csproj --filter "Category=Integration" -c Release
```

### E2E smoke (Playwright)
Frontend smoke tests for login/role routing and basic protected-route behavior (`BoCalcFrontend/BoHolidayCalc/e2e`).

Run locally (API + frontend running):
```powershell
cd BoCalcFrontend/BoHolidayCalc
npm run test:e2e
```

## CI

GitHub Actions (`.github/workflows/ci.yml`) on push/PR to `main` and `dev`:
- **api**: restore/build, start API against Postgres service (migrations+seed smoke), run tests
- **web**: `npm ci`, lint, build
- **e2e**: start Postgres + API, run Playwright smoke tests, upload report artifact

## Decision log (selected)

- **D1/D15:** time-only model; hours stored with precision and formatted for UI; Postgres/FluentMigrator/Linq2DB.
- **D10/D22:** cancellation is request-based (`Approved -> CancellationPending -> Cancelled/Approved`); approved holiday stays booked until accountant decision; cancellation returns hours via ledger entries.
- **D11:** expiry is lazy/idempotent on read + admin trigger (`POST /admin/expire`).
- **D16:** transfer supported with policy/deadline rules (default policy off).
- **D8:** schedule conversion recalculates hours/days with auditability (no money).
- **Neon deploy:** NeonDB used for hosted DB; Npgsql key-value connection string required in deploy env.

(Full planning/decision notes: `C:\Users\bruger\.opencode\plan\bo-holidaycalc-plan.md` in local workspace context.)

## Process / workflow

- Issue-driven development, feature branches, PRs into `dev`/`main`, squash merge.
- Solo project: PR reviews/checklists are self-reviews (documented for exam transparency).
- Board: https://github.com/users/MortenBoHub/projects/4
- Board screenshots: `docs/board/` (add before submission).

## Known limitations / further work

- Playwright E2E is smoke-level (not full UI coverage of every workflow).
- No SSO/refresh-token flow (local JWT demo auth only).
- No payout/money calculations (by design).
- Deploy hardening can be extended (rate limiting, richer audit UI, more observability).

## AI disclosure

AI assistance (OpenCode / GPT-5.2 Codex) was used during development for planning, implementation support, debugging, and documentation drafting. All changes were reviewed and validated locally (build/tests/smoke) before merge; final responsibility for correctness and exam defense is mine.
