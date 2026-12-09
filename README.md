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
| `Dashboard` | "Needs attention" thresholds: awaiting documents > 7 days, Submitted > 2 days, outstanding ≥ 25,000 EUR, and the maximum number of rows |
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

## Key design decisions

| Decision | Why |
|---|---|
| **Modular monolith**: one API, with controllers, services and data separated | One business domain, simple to run and deploy, and transactions stay local. Modules could be split out later if scale requires it |
| **Two controllers, grouped by screen** (`api/claims`, `api/dashboard`) | Documents and communications are claim sub-resources, so they live under `api/claims/{id}/…` |
| **EF Core used directly in services, with no repository or unit-of-work layer** | DbContext already is the unit of work and DbSet the repository. Another layer would add code without adding value |
| **The schema is owned by SQL scripts, not EF migrations**, and the app never creates the database | The schema is explicit and reviewable, and the database is never changed by starting the app. EF only maps onto it |
| **Status workflow on the server** (`ClaimStatusRules`) | One transition map is the source of truth. The UI only offers what the API sends in `allowedNextStatuses`, and the server still validates every request. Rejected and AwaitingDocuments require a comment |
| **Status change and audit event saved atomically** | One `SaveChangesAsync` writes both in a single database transaction, so a status change can never miss its timeline entry |
| **Optimistic concurrency** with `Claims.Version` | The client sends the version it read. The update runs `WHERE Version = @clientVersion`, and a mismatch returns 409 StaleVersion with "reload" in the UI |
| **Exposure rule**: outstanding = max(Estimated − Paid, 0), for open claims only (not Closed or Rejected) | Calculated in one place (`ExposureService`), with the aggregation done in SQL |
| **Currency conversion for dashboard totals only**, with fixed configured rates into EUR | Totals across GBP and EUR markets become comparable. Claim amounts are never converted or stored converted, and the per-currency figures are still shown |
| **Documents on local disk under GUID names**, with metadata in the database | No path traversal, and the content type is set by the server. The file is written first and deleted again if the database save fails |
| **Uploads and messages don't change the claim's `Version` or `UpdatedAt`** | Attaching a document doesn't cause a 409 for someone editing the status, and "days in status" stays accurate |
| **No Swagger** | Avoids Swashbuckle and .NET version conflicts. The `.http` file and this README are the contract |
| **Angular: services plus signal-based component state, with no NgRx** | Few screens, and the server is the source of truth. After every write the UI uses the server's response or reloads |
| **One error interceptor** turns every failure into a single `ApiError` shape | Each screen chooses how to display errors, for example a Reload button for StaleVersion |

### Synchronous vs asynchronous

All user actions (search, view, status change, upload, logging a message) are **synchronous requests**, because the user needs the result straight away. Server I/O is `async`/`await` throughout. Work that doesn't need to block the user is listed below as future background processing: sending email, malware scanning and reporting.

---

## Known gaps and what I'd do next

| Gap | Next step |
|---|---|
| **No automated tests**, a time-boxed trade-off | Start with unit tests for `ClaimStatusRules` (allowed and blocked moves, required comments) and `ExposureService.Outstanding` (overpaid gives 0, Closed and Rejected excluded). Then integration tests for the status change (an event is written atomically, and a stale version gives 409) |
| **No authentication or authorization**. The acting user comes from config | Add an identity provider (e.g. Entra ID), with roles for adjuster and supervisor. Only `CurrentUser` would change for the audit name |
| Communications are **logged, not sent** | Put outbound messages on a queue and send email in a background worker |
| **Fixed exchange rates** | Use a rate provider with dated rates. Only `CurrencyConverter` would change |
| Uploads are checked by size and extension only, with **no malware scanning** | Scan asynchronously after upload, and quarantine files until they're clean |
| Local file storage | Move to object storage (e.g. Azure Blob) with short-lived download links |
| Partner repairers are a **fixed list in code** | Move them to a table with an admin screen |
| No "create claim" screen | Out of scope. Claims come from the seed data |
| Sorting by status is alphabetical | Add a workflow-order sort key if users need it |
