# ProtectYou Claims Workbench

A single workbench for claims adjusters. It replaces the mix of legacy screens, spreadsheets and email they use today:

- **Dashboard**: workload KPIs, claims needing attention, and outstanding liability exposure by market
- **Claims list**: search, status chips, filters, sorting and server-side paging
- **Claim detail**: claimant, policy and liability; a controlled status workflow; the audit timeline; documents; and communications with partner repairers

| Layer | Technology |
|---|---|
| Frontend | Angular 20 (standalone components, signals), Bootstrap 5 (`claims-workbench-ui/`) |
| Backend | ASP.NET Core Web API on .NET 10, EF Core 10 (`ClaimsWorkbench.Api/`) |
| Database | SQL Server LocalDB. The schema and demo data are defined in SQL scripts (`database/`) |

---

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
2. `02_create_tables.sql` creates the tables, keys, indexes and CHECK constraints.
3. `03_seed_data.sql` loads 12 claims across 6 markets in every status, with their history and communications.

To use a different SQL Server instance, pass its name, for example `database\setup-db.cmd "MYPC\SQLEXPRESS"`. Then update the connection string in `ClaimsWorkbench.Api/appsettings.json` to match.

> Running `setup-db.cmd` again **resets** the database: all tables are dropped, recreated and re-seeded.

If you don't have `sqlcmd`, open the three scripts in SSMS or Azure Data Studio and run them in the order above.

**Troubleshooting:** if the script fails with *"Named Pipes Provider: Could not open a connection to SQL Server [121]"*, the LocalDB instance is hung. Force-restart it, then run the script again:

```cmd
sqllocaldb stop MSSQLLocalDB -k
sqllocaldb start MSSQLLocalDB
database\setup-db.cmd
```

## Run the application

**1. Backend** (http://localhost:5005)

```cmd
cd ClaimsWorkbench.Api
dotnet run
```

If the database is missing, the API logs a warning that points to `setup-db.cmd`.

**2. Frontend** (http://localhost:4200), in a second terminal

```cmd
cd claims-workbench-ui
npm install
npx ng serve
```

Open http://localhost:4200.

**Try the API directly:** `ClaimsWorkbench.Api/ClaimsWorkbench.Api.http` has a ready-made request for every endpoint and error case. Use it with VS Code REST Client or Visual Studio.

## Configuration (`ClaimsWorkbench.Api/appsettings.json`)

| Section | What it controls |
|---|---|
| `ConnectionStrings:ClaimsWorkbench` | Database connection (LocalDB by default) |
| `Workbench:CurrentUser` | Name recorded on timeline events, documents and messages ("Demo Adjuster"). There is no login |
| `Dashboard` | "Needs attention" thresholds: awaiting documents > 7 days, awaiting payment > 7 days, Submitted > 2 days, outstanding ≥ 25,000 EUR, and the maximum number of rows |
| `Currency` | Reporting currency (EUR) and fixed conversion rates (`GBP: 1.17`) for dashboard totals |
| `Documents` | Upload folder, size limit (10 MB) and allowed file types |
| `Cors:AllowedOrigins` | Browser origins allowed to call the API (`http://localhost:4200`) |

The frontend's API address is in `claims-workbench-ui/src/environments/environment.ts`.

---

## API contract

All endpoints return JSON. Enums are sent as names (`"UnderReview"`), and dates are UTC in ISO 8601.

**`ClaimsController`, prefix `api/claims`**

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/claims?search=&status=&type=&market=&sortBy=&sortDir=&page=&pageSize=` | Search, filter, sort and page. `sortBy`: claimNumber, reportedAt, updatedAt, status, claimant, market, estimatedAmount. Returns `{ items, page, pageSize, totalCount, totalPages, statusCounts }`. `statusCounts` gives the claims per status for the current filters, ignoring the status filter, and feeds the list chips |
| GET | `/api/claims/{id}` | Claim detail with claimant, policy, liability, timeline, `version` and `allowedNextStatuses` |
| PATCH | `/api/claims/{id}/status` | Body `{ newStatus, comment, version }`. Returns the updated claim |
| GET | `/api/claims/{id}/documents` | Document metadata |
| POST | `/api/claims/{id}/documents` | Upload (`multipart/form-data`, field `file`). Returns 201 |
| GET | `/api/claims/{id}/documents/{documentId}` | Download with the original file name |
| GET | `/api/claims/{id}/communications` | Message history |
| POST | `/api/claims/{id}/communications` | Body `{ direction, recipientType, repairerName?, subject, body }`. Returns 201 |
| GET | `/api/claims/markets` | Markets for the filter dropdown |
| GET | `/api/claims/repairers?market=` | Fixed list of partner repairers |

**`DashboardController`, prefix `api/dashboard`**

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/dashboard/summary` | Totals, counts for every status, and outstanding exposure (EUR total plus per-currency figures) |
| GET | `/api/dashboard/exposure` | Outstanding exposure per market |
| GET | `/api/dashboard/attention` | Open claims needing action, with reasons |

**Errors** are always RFC 7807 ProblemDetails (`application/problem+json`), with `title`, `detail`, a machine-readable `code` and a `traceId` that matches the server log:

| Status | When | `code` |
|---|---|---|
| 400 | Validation failed: missing fields, a required comment missing, a bad file type or size, the wrong repairer for the market | `Validation` |
| 404 | The claim, document or file doesn't exist | `NotFound` |
| 409 | The status move isn't allowed by the workflow | `InvalidTransition` |
| 409 | The claim changed since the client loaded it | `StaleVersion` |
| 503 | The database can't be reached | `DatabaseUnavailable` |
| 500 | An unexpected error. Details are shown only in Development | `ServerError` |

---
