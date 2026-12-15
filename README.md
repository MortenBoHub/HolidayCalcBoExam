# BoHolidayCalc

Holiday time-balance system for the 3rd-semester exam (Business Esbjerg case). The system tracks holiday **time** (hours) only — no money/payouts.

## Status

In progress (Sprint 2). Walking skeleton complete: auth, organization data, pure holiday engine, request/ledger flow, React client happy path, accountant inbox with employee ledger view, future projection, and the cancellation workflow below.

## Cancellation workflow

An approved holiday in the future can only be cancelled through a request. The employee submits a reason (`POST /requests/{id}/cancel`), which sets status `CancellationPending`; the booked absence stays visible and the hours remain consumed until an accountant decides. Approving (`POST /requests/{id}/cancel/approve`) sets `Cancelled`, writes a positive `Cancellation` ledger entry per used lot, and returns the hours. Rejecting (`POST /requests/{id}/cancel/reject`) restores status `Approved` without changing the balance. Started or past holiday cannot be cancelled, and employees can only cancel their own requests.

### Decision log (excerpt)

- **D22 — Cancellation states:** cancellation is modelled as `Approved → CancellationPending → Cancelled | Approved` on the existing request row, with dedicated audit columns and a `Cancellation` ledger entry. The holiday stays booked while the decision is pending, so balances, overlap checks and the team calendar keep treating it as an active booking.

## Stack

- **Frontend:** React + TypeScript + Vite (`BoCalcFrontend/BoHolidayCalc`)
- **Backend:** ASP.NET Core Web API (.NET 9) (`BoHolidayCalcAPI/BoHolidayCalcAPI.API`)
- **Service layer:** `BoHolidayCalcService/BoHolidayCalcService.service`
- **Repo/data layer:** `BoHolidayCalcRepo/BoHolidayCalcRepo.repo`
- **Database:** PostgreSQL (planned, Docker locally)

## Links

- Project board: https://github.com/users/MortenBoHub/projects/4
- API: http://localhost:5234 (Development)
- OpenAPI: http://localhost:5234/openapi/v1.json
- Client: http://localhost:5173 (Development)

## Run locally

### Prerequisites

- .NET 9 SDK
- Node.js + npm

### Database

```powershell
docker compose up -d
```

PostgreSQL is exposed on port `5433` because port `5432` may already be in use.
Migrations are applied automatically when the API starts.

### Backend

```powershell
dotnet build BoHolidayCalc.sln
dotnet run --project BoHolidayCalcAPI/BoHolidayCalcAPI.API/BoHolidayCalcAPI.API.csproj --launch-profile http
```

### Frontend

```powershell
cd BoCalcFrontend/BoHolidayCalc
npm install
npm run dev
```

Then open http://localhost:5173. The client uses a generated API client in
`src/api/api.ts`; regenerate it with `npm run generate:api` while the API is running.

## Process

- Sprint 1: 10–13 Dec (walking skeleton)
- Sprint 2: 14–15 Dec (depth + ship)
- Submission: 16 Dec, 12:00

Board screenshots will be added under `docs/board/`.

## Documentation (to be completed)

- Security / authorization matrix
- Test strategy (unit, integration, E2E) and how to run
- Board progression
- Lighthouse before/after
- Further work
- AI disclosure
- Decision log
