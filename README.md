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
```

Use the same password you put in `.env`.

### 4. Build the .NET solution

```powershell
dotnet build TaskManagement.slnx
```

The API host is still empty. Database use starts in a later phase.

### 5. Start the React client

```powershell
cd client
npm install
npm run dev
```
