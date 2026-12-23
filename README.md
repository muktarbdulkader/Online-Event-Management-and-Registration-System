# Online Event Management and Registration System

Haramaya University — College of Computing and Informatics — Department of Software Engineering  
Course: Event-Driven Programming

This repository contains the backend REST API built with **ASP.NET Core 8 Web API**, **Entity Framework Core 8**, and **SQL Server**.

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Microsoft SQL Server (local instance or SQL Server Express / LocalDB)
- `dotnet-ef` CLI tool (`dotnet tool install --global dotnet-ef --version 8.0.11`)

---

## Configure Secrets (Required)

No secrets are stored in `appsettings.json`. Set your SQL Server connection string and JWT signing key using `dotnet user-secrets` from `server/EventSystem.Api`:

```bash
cd server/EventSystem.Api

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=EventSystemDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:Key" "REPLACE_WITH_A_STRONG_SECRET_KEY_AT_LEAST_32_CHARS"
```

Alternatively, supply them via environment variables:
- `ConnectionStrings__DefaultConnection`
- `Jwt__Key`

---

## Apply Database Migrations

From `server/EventSystem.Api`:

```bash
dotnet ef database update
```

In `Development` mode, the API also runs pending migrations and seeds initial data automatically at startup via `DbSeeder`.

The full SQL schema script exported from EF Core migrations is located at:
- `database/01_schema.sql`

---

## Run the API

From `server/EventSystem.Api`:

```bash
dotnet run
```

Once running, open Swagger UI at:
- `http://localhost:5121/swagger` (HTTP profile)
- `https://localhost:7135/swagger` (HTTPS profile)

CORS is configured to allow the React dev server at `http://localhost:5173`.

---

## Development Seed Accounts

| Role | Email | Password |
| :--- | :--- | :--- |
| Administrator | `admin@event.com` | `Admin@123` |
| Organizer | `organizer@event.com` | `Organizer@123` |
| Participant | `participant@event.com` | `Participant@123` |

Seed data also includes:
- 5 categories: `Seminar`, `Workshop`, `Conference`, `Training`, `Social`
- 6 sample events across all statuses (`Published`, `Pending`, `Approved`, `Rejected`, `Cancelled`)
- Sample registrations (including confirmed and cancelled) and 1 attendance check-in record
- Sample notifications and an activity log entry

---

## Server Folder Structure

```text
server/EventSystem.Api/
├── Controllers/        # Thin REST API controllers (Auth, Users, Categories, Events, Registrations, Attendance, Notifications, Reports, ActivityLogs)
├── Data/               # AppDbContext (Fluent API + CHECK constraints) and DbSeeder
├── DTOs/               # Request/response DTOs grouped by feature
├── Exceptions/         # Custom application exceptions (NotFound, Validation, Unauthorized, Forbidden, Conflict, BusinessRule)
├── Helpers/            # ApiResponse, PagedResult, Constants/Enums, ClaimsExtensions
├── Middleware/         # Global ExceptionMiddleware
├── Migrations/         # EF Core migrations
├── Models/             # Entity models matching the finalized logical schema
├── Services/           # Business logic implementations
│   └── Interfaces/     # Service contracts
├── appsettings.json    # Non-secret configuration placeholders
└── Program.cs          # DI, EF Core, JWT, CORS, Swagger, and pipeline setup
```
