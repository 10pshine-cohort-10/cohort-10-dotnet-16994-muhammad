# Task Management Tool

Cohort 10 — .NET Fullstack (.NET+ReactJS) assignment for Muhammad Bilal.

Product name in the app: **Anjaam**.

## Prerequisites

- Docker Desktop (for local SQL Server)
- .NET 10 SDK
- Node.js with npm
- Git

SQL Server credentials and JWT keys stay on your machine. They are not committed.

## Local run

### 1. Create a local `.env` for Compose

```powershell
copy .env.example .env
```

Edit `.env` and set a strong `MSSQL_SA_PASSWORD` (upper, lower, digit, and symbol).

### 2. Start SQL Server

SQL is bound to localhost only (`127.0.0.1:1433`).

```powershell
docker compose up -d
```

### 3. Set the API connection string (User Secrets)

```powershell
dotnet user-secrets init --project src/TaskManagement.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=Anjaam;User Id=sa;Password=YOUR_LOCAL_PASSWORD;TrustServerCertificate=True;Encrypt=False" --project src/TaskManagement.Api
dotnet user-secrets set "Seed:AdminPassword" "YOUR_ADMIN_PASSWORD" --project src/TaskManagement.Api
dotnet user-secrets set "Jwt:Key" "YOUR_LONG_RANDOM_SECRET_AT_LEAST_32_CHARS" --project src/TaskManagement.Api
```

Use the same SQL password you put in `.env`. `Seed:AdminPassword` must meet the app rules (8+ characters, upper, lower, digit, symbol). It seeds Local Admin at `admin@anjaam.test`. `Jwt:Key` signs 60-minute Anjaam access tokens (issuer/audience `Anjaam`). Do not commit real passwords or JWT keys.

### 4. Build the .NET solution

```powershell
dotnet build TaskManagement.slnx
```

Starting the API applies migrations and seeds categories plus the local admin when `Seed:AdminPassword` is set.

### 5. Start the API

```powershell
dotnet run --project src/TaskManagement.Api
```

Default URL: `http://localhost:5083`.

- Liveness (no SQL): `GET /health/live`
- Readiness (checks SQL): `GET /health/ready`
- Swagger UI (Development only): `http://localhost:5083/swagger`
- CORS allows the Vite origin `http://localhost:5173`
- SignalR hub: `/hubs/tasks`
- Serilog writes request and error logs to the console. Passwords and tokens are not logged.

### 6. Start the React client

```powershell
cd client
copy .env.example .env
npm install
npm run dev
```

`client/.env` sets `VITE_API_BASE_URL` (default `http://localhost:5083`). Vite defaults to `http://localhost:5173`.

### 7. Sign in

Open `http://localhost:5173`.

- Local Admin: email `admin@anjaam.test`, password = the value you set in `Seed:AdminPassword`.
- Signup creates a **User** only (not Admin). After signup, sign in to open the shell; the dashboard is the home page.
- The access token is stored in `sessionStorage` under `anjaam.accessToken` and cleared on logout or when the browser session ends.

## Tests

Unit and integration tests do **not** require Docker or SQL Server. Integration tests use an in-memory SQLite database.

Stop any running `TaskManagement.Api` process before building or testing on Windows, or MSBuild may fail copying locked DLLs.

From the repository root:

```powershell
dotnet test TaskManagement.slnx
```

Run one project:

```powershell
dotnet test tests/TaskManagement.UnitTests/TaskManagement.UnitTests.csproj
dotnet test tests/TaskManagement.IntegrationTests/TaskManagement.IntegrationTests.csproj
```

There is no separate frontend unit-test suite; use `npm run build` in `client` to verify the client compiles.

Client end-to-end tests use Playwright (Chromium, Firefox, WebKit). With the API on `http://localhost:5083` and Vite on `http://localhost:5173`:

```powershell
cd client
npm run test:e2e
```

First-time browser install: `npx playwright install`. Optional env: `PLAYWRIGHT_BASE_URL`, `PLAYWRIGHT_API_BASE_URL`.

## SonarQube

Scanner config for C# and JavaScript is in `SonarQube.Analysis.xml`. Status and how to run a live scan: [docs/sonar-status.md](docs/sonar-status.md).

```powershell
.\scripts\run-sonar.ps1
```

A live scan needs `SONAR_HOST_URL` and `SONAR_TOKEN`. Without them the script exits 0 and reports that the scan is blocked. A missing SonarQube server does not block building or testing the app.
