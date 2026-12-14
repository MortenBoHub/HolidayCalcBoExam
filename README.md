# BoHolidayCalc

Holiday time-balance system for the 3rd-semester exam (Business Esbjerg case). The system tracks holiday **time** (hours) only — no money/payouts.

## Status

In progress (Sprint 1). Repo hygiene and project scaffolding.

## Stack

- **Frontend:** React + TypeScript + Vite (`BoCalcFrontend/BoHolidayCalc`)
- **Backend:** ASP.NET Core Web API (.NET 9) (`BoHolidayCalcAPI/BoHolidayCalcAPI.API`)
- **Service layer:** `BoHolidayCalcService/BoHolidayCalcService.service`
- **Repo/data layer:** `BoHolidayCalcRepo/BoHolidayCalcRepo.repo`
- **Database:** PostgreSQL (planned, Docker locally)

## Links

- Project board: https://github.com/users/MortenBoHub/projects/4
- API: *(not deployed yet)*
- Client: *(not deployed yet)*

## Run locally

### Prerequisites

- .NET 9 SDK
- Node.js + npm

### Backend

```powershell
dotnet build BoHolidayCalc.sln
dotnet run --project BoHolidayCalcAPI/BoHolidayCalcAPI.API/BoHolidayCalcAPI.API.csproj
```

### Frontend

```powershell
cd BoCalcFrontend/BoHolidayCalc
npm install
npm run dev
```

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
