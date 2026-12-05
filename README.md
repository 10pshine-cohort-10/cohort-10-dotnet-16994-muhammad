# Task Management Tool

Cohort 10 — .NET Fullstack (.NET+ReactJS) assignment for Muhammad Bilal.

Product name in the app: **Anjaam**.

## Local run

Local SQL Server credentials (development only; not for production):

- User: `sa`
- Password: `Anjaam_Local_Sql_2026!`

The same password is in `docker-compose.yml` and `src/TaskManagement.Api/appsettings.Development.json`.

### 1. Start SQL Server

```powershell
docker compose up -d
```

### 2. Build the .NET solution

```powershell
dotnet build TaskManagement.slnx
```

The API host is still empty. Database use starts in a later phase.

### 3. Start the React client

```powershell
cd client
npm install
npm run dev
```
