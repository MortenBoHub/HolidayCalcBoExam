# BoHolidayCalc

Holiday time-balance system for the 3rd-semester exam (Business Esbjerg case). The system tracks holiday **time (hours)** only — no money/payouts.

## Deployed system

- **Client app (frontend):** https://holidaycalc.onrender.com
- **API:** https://holidaycalcboexam.onrender.com
- **API health:** https://holidaycalcboexam.onrender.com/health
- **OpenAPI (JSON):** https://holidaycalcboexam.onrender.com/openapi/v1.json

Demo logins (password `ChangeMe123!`):
- `employee@businessesbjerg.com` (Employee)
- `accountant@businessesbjerg.com` (Accountant)
- `owner@businessesbjerg.com` (SystemOwner)

## Current state of the project

### What works
- Login with JWT auth and role-based access (Employee / Accountant / SystemOwner).
- SystemOwner can create and delete login users (API + admin UI) with role/email validation and DB uniqueness constraints.
- Employee flow: view own balance, projection, ledger/history, submit holiday request, request cancellation.
- Accountant/owner flow: view employee balances/requests/ledger, approve/reject requests, approve/reject cancellation, handle transfers, manage schedules.
- Holiday rules/engine: accrual, day-cost calculation, balance/ledger tracking, schedule conversion, transfer workflow, expiry handling (lazy/idempotent + admin trigger), obstacles with audit trail.
- Calendar/admin/rules endpoints and frontend pages for the implemented workflows.
- PostgreSQL + FluentMigrator migrations (auto-applied on startup) + demo seed data.
- CI (GitHub Actions): API build/test + web lint/build + Playwright E2E smoke job.
- Cloud deploy: frontend + API on Render, database on Neon Postgres.

### Known bugs / limitations
- **Calendar (Årsoversigt/month view):** approved holiday is stored correctly (DB/API) but may not display correctly as green absence bars in all cases (calendar mode handling and per-employee row/date mapping in the calendar UI need fixing).
- No single end-to-end admin wizard for "create employee + schedule + login user" (employee/schedule CRUD and user management exist as separate flows).
- Global rule/calendar-day administration is available via API (owner-protected), but there is no dedicated admin UI.
- Playwright E2E coverage is smoke-level (not full UI coverage of every workflow).
- No refresh-token/SSO flow (local JWT demo auth only).
- No payout/money calculations (by design; time-only system).
- Some admin UX is minimal (exam-scope focused).
- Browser extension noise may appear in console; Lighthouse should be run in a clean/incognito profile for best accuracy.

## Security / authorization (who can access what)

**Authentication**
- JWT bearer authentication (`POST /auth/login`, `GET /auth/me`).
- No public registration; demo users are seeded, and SystemOwner can create/delete login users (`GET/POST/DELETE /users`, admin UI).

**Roles**
- `Employee`
- `Accountant` (management role)
- `SystemOwner` (management/owner role)

**Access rules (summary)**

| Area | Employee | Accountant | SystemOwner |
|---|---|---:|---:|
| Login / own profile (`/auth/me`) | Yes | Yes | Yes |
| Create/list/delete login users (`/users`, admin UI) | No (403) | No (403) | Yes |
| Own balance / projection / ledger / requests | Yes | Yes (as authenticated user) | Yes |
| Create own holiday request / cancellation request | Yes | Yes | Yes |
| View other employees' balances/ledgers/requests (management endpoints) | No (403) | Yes | Yes |
| Approve/reject holiday or cancellation requests | No (403) | Yes | Yes |
| Transfer admin/pending/approve-reject | No (403) | Yes | Yes |
| Schedule/admin management endpoints (owner/admin scope) | No | Limited by endpoint policy | Yes / as configured |
| Rules/obstacles/admin operations (protected endpoints) | No (403) | Yes (where allowed) | Yes |

**Enforcement**
- Endpoint authorization policies (`EmployeePolicy`, `AccountantPolicy`, `SystemOwnerPolicy`).
- Server-side resource checks for own-data access.
- DB constraints (e.g. single active accountant/owner partial unique indexes).
- CORS restricted to configured frontend origins (`Cors__AllowedOrigins`).

## Testing strategy (TDD / TL)

**Approach:** Primarily **TL (Test-Later)**.
- I implemented features first, then added/expanded unit and integration tests to lock behavior.
- For the core holiday engine/calculation rules, I used focused unit tests heavily to validate rule behavior and edge cases.

**What is tested**
- **Unit tests (xUnit):** accrual, day-cost, eligibility, debt/cap rules, schedule conversion, projection, transfer rules, etc.
- **Integration tests (xUnit + real Postgres):** request lifecycle, cancellation, transfer, schedule conversion, expiry/rules, obstacles, API auth negatives (401/403), and DB constraint (single active accountant/owner).
- **E2E smoke (Playwright):** login + role routing + basic protected route behavior.

**How to run**
```powershell
# Unit tests
dotnet test BoHolidayCalcTests/BoHolidayCalcTests.csproj --filter "Category!=Integration" -c Release

# Integration tests (requires Postgres; default localhost:5433 or HOLIDAYCALC_DB)
dotnet test BoHolidayCalcTests/BoHolidayCalcTests.csproj --filter "Category=Integration" -c Release

# Frontend lint/build
cd BoCalcFrontend/BoHolidayCalc
npm run lint
npm run build

# Playwright E2E smoke (requires API + frontend running)
npm run test:e2e
```

## GitHub Project board progression (halfway and at the end)

- **Board:** https://github.com/users/MortenBoHub/projects/4
- Screenshots below show progression from halfway to near-finish to done.

**Halfway**
![GitHub Projects board halfway](docs/board/GitHub%20Projects%20Halfway.png)

**Almost finished**
![GitHub Projects board almost finished](docs/board/GitHub%20Projects%20%20Almost%20finished.png)

**Done (end)**
![GitHub Projects board done](docs/board/GitHub%20Projects%20Board%20DONE.png)

## Sustainability (Lighthouse before/after)

Lighthouse was run on the deployed frontend. I added security/response headers (CSP, COOP, X-Frame-Options, nosniff, Referrer-Policy, Permissions-Policy) and redeployed, then reran Lighthouse.

**Before**
![Lighthouse before](docs/Lighthouse/Lighthouse%20before.png)

**After**
![Lighthouse after](docs/Lighthouse/Lighthouse%20after.png)

## Further work

- Add full E2E coverage for all main workflows (request -> approve -> cancel/transfer -> admin rule changes).
- Add proper halfway board snapshot/process evidence during development.
- Improve admin UX and validation feedback polish.
- Add refresh-token/SSO-ready auth architecture (if needed beyond exam scope).
- Add more observability (structured logs/metrics/tracing) and rate limiting.
- Add stronger API documentation UI in production (Swagger UI) in addition to OpenAPI JSON.

## AI disclosure

I used AI assistance (OpenCode / GPT-5.2 Codex) during this project.

- **Files generated/assisted by AI:** AI assisted with code and documentation changes across backend/frontend/tests/README (including integration tests, deploy config files like `Dockerfile`/`render.yaml`, and this README draft). All generated/assisted changes were reviewed and adjusted by me.
- **How AI was used for feedback:** I used AI to debug errors (e.g. Neon/Npgsql connection string format, CI/test failures, deploy issues), review implementation choices, and suggest fixes.
- **AI used for brainstorming:** Yes. I used AI to break down the exam requirements into backlog/sprint tasks and to plan implementation order.
- **AI used for generating text:** Yes. AI helped draft README/documentation text and PR/commit wording; I edited and verified the final content.

## Tech stack / local run (reference)

- **Frontend:** React + TypeScript + Vite (`BoCalcFrontend/BoHolidayCalc`)
- **Backend:** ASP.NET Core Web API (.NET 9) (`BoHolidayCalcAPI/BoHolidayCalcAPI.API`)
- **DB:** PostgreSQL (Neon in deploy, Docker locally)
- **Migrations:** FluentMigrator (auto-applied on startup)

### Local run
```powershell
docker compose up -d
dotnet build BoHolidayCalc.sln
dotnet run --project BoHolidayCalcAPI/BoHolidayCalcAPI.API/BoHolidayCalcAPI.API.csproj --launch-profile http
cd BoCalcFrontend/BoHolidayCalc
npm install
npm run dev
```
