# Anjaam — Task Management Tool

**10Pearls Shine — Cohort 10 (.NET Fullstack: ASP.NET Core + React.js)**  
**Author:** Muhammad Bilal · FAST-NUCES Karachi

Full-stack task management web application built with **ASP.NET Core (.NET 10)**, **Entity Framework Core**, **SQL Server**, and **React.js (Vite)**.

---

## Tech Stack

- **Backend:** ASP.NET Core (.NET 10), Clean Architecture, EF Core, SQL Server, ASP.NET Core Identity, JWT
- **Frontend:** React 19, React Router, Vite, `@microsoft/signalr`
- **Logging & Errors:** Serilog (with sensitive-data redaction), Global `IExceptionHandler` (`ProblemDetails`)
- **Real-Time & Data:** SignalR (`/hubs/tasks`), CSV Export & Import
- **Testing & Quality:** xUnit (84 unit + 42 integration tests), Playwright E2E, SonarCloud & SonarScanner (`SonarQube.Analysis.xml`)

---

## Key Features

- **Auth & Roles:** User registration, JWT login, profile endpoint, and role-based access (`Admin` sees all tasks/counts & users; `User` manages own tasks).
- **Task Management:** Full CRUD, user assignment, priorities, categories, due dates, search, filtering, and pagination.
- **Real-Time Updates:** Live task sync across clients via SignalR (`/hubs/tasks`).
- **CSV Export / Import:** Export filtered tasks and bulk-import tasks from CSV.
- **Logging & Error Handling:** Serilog request/error logging and centralized `ProblemDetails` exception handling.

---

## Application Screens

| Sign Up / Log In | Dashboard |
| :---: | :---: |
| ![Sign Up and Log In](docs/anjaam-auth-mockup-serif-theme.jpg) | ![Dashboard](docs/anjaam-dashboard-mockup.jpg) |
| **Task List** | **Task Detail** |
| ![Task List](docs/anjaam-task-list-mockup.jpg) | ![Task Detail](docs/anjaam-task-detail-mockup.jpg) |
| **New / Edit Task** | **User Profile** |
| ![New and Edit Task](docs/anjaam-task-form-mockup.jpg) | ![User Profile](docs/anjaam-profile-mockup.jpg) |

---

## Quick Start

### Prerequisites
- .NET 10 SDK, Node.js, Docker Desktop

### 1. Database & Secrets
```powershell
copy .env.example .env   # set MSSQL_SA_PASSWORD
docker compose up -d

dotnet user-secrets init --project src/TaskManagement.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=Anjaam;User Id=sa;Password=YOUR_LOCAL_PASSWORD;TrustServerCertificate=True;Encrypt=False" --project src/TaskManagement.Api
dotnet user-secrets set "Seed:AdminPassword" "YOUR_ADMIN_PASSWORD" --project src/TaskManagement.Api
dotnet user-secrets set "Jwt:Key" "YOUR_LONG_RANDOM_SECRET_AT_LEAST_32_CHARS" --project src/TaskManagement.Api
```
- Replace `YOUR_LOCAL_PASSWORD` with the same value you set for `MSSQL_SA_PASSWORD` in `.env`.
- `Seed:AdminPassword` must be at least 8 characters with uppercase, lowercase, a digit, and a symbol (if unset, admin seeding is skipped with a warning).

### 2. Run Backend & Frontend
```powershell
# Terminal 1 — API (http://localhost:5083, Swagger at /swagger)
dotnet run --project src/TaskManagement.Api

# Terminal 2 — React Client (http://localhost:5173)
cd client
copy .env.example .env
npm install
npm run dev
```
- **Local Admin:** `admin@anjaam.test` (password from `Seed:AdminPassword`)
- **Standard User:** Register at `/signup`

---

## Testing

```powershell
# .NET Unit (84) + Integration (42) tests (uses in-memory SQLite, no Docker required)
dotnet test TaskManagement.slnx

# Frontend lint & build
cd client
npm run lint
npm run build
```

---

## SonarQube / SonarCloud

- **Live Dashboard:** [SonarCloud — cohort-10-dotnet-16994-muhammad](https://sonarcloud.io/project/overview?id=MuhammadBilal64_cohort-10-dotnet-16994-muhammad)
- **Config:** [SonarQube.Analysis.xml](SonarQube.Analysis.xml) · [scripts/run-sonar.ps1](scripts/run-sonar.ps1)
