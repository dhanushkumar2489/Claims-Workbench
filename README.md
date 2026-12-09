# ProtectYou Claims Workbench

A claims-handling workbench for adjusters: a dashboard, a searchable claims list and a claim detail view with a status workflow, documents and communications.

- **Backend:** ASP.NET Core Web API on .NET 10 with EF Core 10 (`ClaimsWorkbench.Api/`)
- **Frontend:** Angular 20 with Bootstrap 5 (`claims-workbench-ui/`)
- **Database:** SQL Server LocalDB, with the schema and demo data defined in SQL scripts (`database/`)

## Prerequisites

| Tool | Version | Check |
|---|---|---|
| .NET SDK | 10.x (pinned by `global.json`) | `dotnet --list-sdks` |
| Node.js | 22 LTS (or 20.19+) | `node -v` |
| Angular CLI | 20.x (optional; `npx ng` also works) | `ng version` |
| SQL Server LocalDB | any recent version (installed with Visual Studio) | `sqllocaldb info` |
| sqlcmd | any version | `sqlcmd -?` |

## First-time setup: create the database

The application does **not** create the database itself. Run this once before the first start, from the repo root:

```cmd
database\setup-db.cmd
```

This starts LocalDB and runs the three scripts in order:

1. `01_create_database.sql` creates the `ClaimsWorkbench` database.
2. `02_create_tables.sql` creates the tables.
3. `03_seed_data.sql` loads 12 demo claims across 6 markets.

To use a different SQL Server instance, pass its name, for example `database\setup-db.cmd "MYPC\SQLEXPRESS"`. Then update the connection string in `ClaimsWorkbench.Api/appsettings.json` to match.

> Running `setup-db.cmd` again **resets** the database: all tables are dropped, recreated and re-seeded.

If you don't have `sqlcmd`, open the three scripts in SSMS or Azure Data Studio and run them in the order above.

## Run the application

**1. Backend** (http://localhost:5005)

```cmd
cd ClaimsWorkbench.Api
dotnet run
```

**2. Frontend** (http://localhost:4200), in a second terminal

```cmd
cd claims-workbench-ui
npm install
npx ng serve
```

Open http://localhost:4200.

<!-- Sections added in later steps: API endpoints, key design decisions, known gaps. -->
