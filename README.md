# Task Management Tool

Cohort 10 — .NET Fullstack (.NET+ReactJS) assignment for Muhammad Bilal.

Product name in the app: **Anjaam**.

## Local run

The SQL Server `sa` password below is for local development only. It matches `docker-compose.yml` and `src/TaskManagement.Api/appsettings.Development.json`.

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
