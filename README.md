# BoHolidayCalc

Holiday time-balance system for the 3rd-semester exam (Business Esbjerg case). The system tracks holiday **time** (hours) only — no money/payouts.

## Status

In progress (Sprint 1). Walking skeleton complete: auth, organization data, pure holiday engine, request/ledger flow, React client happy path, and accountant inbox with employee ledger view.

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
