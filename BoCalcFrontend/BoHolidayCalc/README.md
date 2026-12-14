# BoHolidayCalc client

React + TypeScript + Vite client for the BoHolidayCalc exam project.

## Run locally

Start the API first:

```powershell
docker compose up -d
dotnet run --project BoHolidayCalcAPI/BoHolidayCalcAPI.API/BoHolidayCalcAPI.API.csproj --launch-profile http
```

The API listens on `http://localhost:5234` and exposes its OpenAPI document at
`http://localhost:5234/openapi/v1.json` in Development.

Then start the client:

```powershell
cd BoCalcFrontend/BoHolidayCalc
npm install
npm run dev
```

Open `http://localhost:5173`.

Copy `.env.example` to `.env` to override the API base URL if needed.

## Demo logins

| Role | Email | Password |
|---|---|---|
| Employee | `employee@businessesbjerg.com` | `ChangeMe123!` |
| Accountant | `accountant@businessesbjerg.com` | `ChangeMe123!` |
| Owner | `owner@businessesbjerg.com` | `ChangeMe123!` |

The login page has buttons that fill these credentials.

## Generated API client

`src/api/api.ts` is generated from the API OpenAPI document with
`swagger-typescript-api`. Regenerate it while the API is running:

```powershell
npm run generate:api
```

`src/api/client.ts` is a small hand-written wrapper around the generated client.
It stores the JWT in `sessionStorage`, attaches it to requests, and converts
HTTP errors into application errors.

## Structure

- `src/auth/` — auth context, role guards, and role constants.
- `src/components/` — balance cards, request form, and request list.
- `src/pages/` — login page, dashboard, and team calendar.
- `src/types.ts` — client-side DTOs.
- `src/utils/format.ts` — Danish formatting helpers.

## Routes

| Route | Roles | Purpose |
|---|---|---|
| `/login` | all | Danish login page with demo logins. |
| `/min-ferie` | Employee | Own balance, requests, and ledger. |
| `/overblik` | Accountant, SystemOwner | Requests awaiting decision. |
| `/kalender` | all signed-in roles | Team calendar year overview and month grid. |

The team calendar shows approved holiday for everyone. Pending requests are returned
only to Accountant/SystemOwner, and balances are never part of the calendar response.

All user-facing text is in Danish.

## Checks

```powershell
npm run build
npm run lint
```
