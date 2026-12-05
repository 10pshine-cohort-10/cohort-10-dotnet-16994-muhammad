# Task Management Tool

Cohort 10 — .NET Fullstack (.NET+ReactJS) assignment for Muhammad Bilal.

Product name in the app: **Anjaam**.

## Local run

SQL Server credentials stay on your machine. They are not committed.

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
- Serilog writes request and error logs to the console. Passwords and tokens are not logged.

### 6. Start the React client

```powershell
cd client
npm install
npm run dev
```

Vite defaults to `http://localhost:5173`.
