# AI Working Journal

This journal records how the AI assistant (Claude Code) was used to build the ProtectYou Claims Workbench.

**Who owned what:** the developer guided and designed the architecture at every step of implementation. They set the stack, the database approach, the project structure, the API shape and the delivery process, and they reviewed and committed each step themselves. The AI produced plans and code within that direction. Where the developer overrode or corrected an AI suggestion, the entry says so.

Each entry records the prompt or intent, what the AI suggested, what the developer decided, and why.

---

## Planning: architecture and plan review

**Prompt:** Produce an implementation plan for the Claims Workbench from the requirement.

**AI suggested:** Angular + ASP.NET Core modular monolith, SQL Server with EF Core migrations and auto-seed on startup, xUnit tests, Swagger, and a richer dashboard-style UI. It also suggested separate small controllers for dashboard, documents and communications.

**Developer decisions (overrides):**
| Decision | AI's original suggestion | Developer's reason |
|---|---|---|
| .NET 10 | .NET 8 LTS offered as the default | Use the current SDK |
| SQL Server LocalDB | LocalDB or Developer edition | Light setup, no extra install |
| Hand-written SQL scripts (create DB, tables, seed) run manually as a first-run prerequisite | EF Core migrations + auto-seed on startup | Schema is explicit and reviewable, and the app never creates or changes the database on its own |
| No tests | ~5 xUnit tests as an option | Not required by the deliverables. Recorded in README "Known gaps" |
| No Swagger | Swashbuckle | Developer had hit `TypeLoadException: Method 'GetSwagger' ... does not have an implementation` with Swashbuckle 9.x on a newer .NET before, and did not need Swagger |
| Two controllers grouped by screen, with a shared route prefix (`api/dashboard`, `api/claims`) | Several small controllers, previously one `MiscControllers` file | Fewer, cohesive controllers. Documents and communications are claim sub-resources, so they go under `api/claims/{id}/...` |
| Entities, DTOs and DbContext in one `Data/` folder | Separate top-level `Entities/`, `Dtos/`, `Data/` folders | Simpler project layout |
| A simpler hand-built Bootstrap UI | A richer dashboard-style UI | Keep focus on function, not visuals |
| Step-by-step delivery, with a review after each step | Build steps 1–8 in one go | Developer wanted to review each step |
| No git actions by the AI. The developer commits after each step | AI does git init and commits | Developer controls the commit history |

---

## Step 1: Scaffold backend and frontend

**Prompt:** Scaffold the .NET 10 Web API and the Angular app, with no git actions and no Swagger.

**What the AI did:**
- `dotnet new webapi --framework net10.0 --use-controllers --no-openapi --no-https`. The `--no-openapi` flag means no Swashbuckle or OpenAPI package is referenced, which rules out the earlier `GetSwagger` error. It also removed the template's WeatherForecast files.
- Added `global.json` pinning SDK 10.0.405 (roll-forward `latestFeature`), so `dotnet` doesn't pick a different installed SDK (6 and 9 are also on the machine).
- Created the folders agreed in the plan: `Controllers/`, `Services/`, `Middleware/`, and `Data/` with `Entities/` and `Dtos/` inside.
- `ng new` (Angular 20, standalone, routing, SCSS, no SSR, `--skip-git`, `--skip-tests`) and Bootstrap 5 imported in `styles.scss`. Minimal shell with a navbar and a router outlet.
- Root `.gitignore` for .NET, Node/Angular and the runtime `uploads/` folder.

**Issue hit and fixed:** `dotnet add package Microsoft.EntityFrameworkCore.SqlServer` picked the latest version, 11.0.1, which targets net11.0 only, so the restore failed (NU1202). The AI pinned it to **10.0.16**, the latest 10.x. This is the same class of problem the developer had seen with Swashbuckle: an unpinned package version that doesn't match the runtime. Packages are pinned to exact versions from now on.

**Developer review (override):** The developer removed the `backend/` and `frontend/` wrapper folders. `ClaimsWorkbench.Api/`, `claims-workbench-ui/`, `ClaimsWorkbench.slnx` and `global.json` now sit at the repo root, giving a flatter layout with one fewer level to navigate. The AI moved them and fixed the `uploads/` path in `.gitignore`. Both projects were rebuilt after the move and passed.

Final layout:
```
Claims-Workbench/
├── ClaimsWorkbench.Api/
├── claims-workbench-ui/
├── database/
├── ClaimsWorkbench.slnx
├── global.json
├── README.md
└── AI-WORKING-JOURNAL.md
```

---

## Step 2: Database scripts (create, tables, seed)

**Prompt:** Write the DB scripts that must be run before the first start of the application. Do not create the database.

**Developer's direction:** The schema is owned by hand-written SQL scripts that the developer runs manually. The application must never create or migrate the database (no EF migrations, no `EnsureCreated`, no auto-seed).

**What the AI did:**
- `01_create_database.sql`: creates `ClaimsWorkbench` only if it doesn't exist.
- `02_create_tables.sql`: six tables (`Claimants`, `Policies`, `Claims`, `ClaimEvents`, `ClaimDocuments`, `Communications`) with FKs, unique keys, indexes and CHECK constraints. Re-running it drops and recreates the tables, so it doubles as a local reset. The header warns about this.
- `03_seed_data.sql`: 12 claims, 2 in each of 6 markets (UK, Ireland, Germany, France, Spain, Netherlands), covering all 7 statuses. It also loads the status history and 5 communications. It runs in one transaction with `XACT_ABORT`, and it can be re-run because it deletes existing data first.

**Design choices the AI proposed:**
| Choice | Reason |
|---|---|
| Status, type and liability stored as readable strings with CHECK constraints, not int codes | The data reads clearly in SQL, and the DB itself rejects invalid values |
| `Claims.Version INT` as the concurrency token, incremented by the API | Easy to send from Angular and easy to read. `rowversion` was the alternative, but it is opaque binary |
| Seed dates relative to `SYSUTCDATETIME()` | Age-based rules such as "awaiting documents > 7 days" give results whenever the data is seeded |
| Every seeded history follows the agreed transition map, and `Version = 1 + number of status changes` | The seed data looks as if it had gone through the real workflow, so the Timeline tab is consistent |
| Explicit IDs via `IDENTITY_INSERT` | IDs are predictable, and it avoids the `DBCC CHECKIDENT RESEED 0` gotcha where a never-used table starts at 0 |
| No `ClaimDocuments` seeded | Their files wouldn't exist in `uploads/`, so downloads would fail |
| Money in the policy currency (GBP or EUR), no conversion | Kept simple. Listed in README "Known gaps" |

**Verification:** All three scripts passed a `SET PARSEONLY ON` syntax check against LocalDB. For scripts 02 and 03 the check ran on temporary copies without the `USE` line, because the database doesn't exist yet. Nothing was executed, and the check confirmed the `ClaimsWorkbench` database was not created.

**Developer review: how should the reviewer set up the DB?** The developer asked whether there was a better approach than asking the reviewer to run three SQL scripts by hand, and asked the AI to lay out the alternatives. The AI compared seven:

| Option | Outcome |
|---|---|
| App runs the scripts on startup if the DB is missing | Not chosen: the app would then create the database |
| DbUp (versioned embedded scripts) | Not chosen: extra package, and the scripts would need to be one-shot |
| **One-command setup script calling `sqlcmd`** | **Chosen by the developer** |
| EF Core migrations + `Migrate()` | Not chosen: schema defined twice |
| `EnsureCreated()` + seed in C# | Not chosen: ignores the scripts, no upgrade path |
| Docker SQL Server | Not chosen: reviewer would need Docker |
| SQLite | Not chosen: changes the agreed database |

The AI recommended combining the startup option with the setup script. **The developer chose the setup script only**, which keeps the rule that the application never creates or changes the schema while still reducing the reviewer's work to one command.

**Result:** `database/setup-db.cmd` starts LocalDB and runs `01` to `03` in order. It stops at the first error (`sqlcmd -b`), takes an optional server name for non-LocalDB instances, and checks up front that `sqlcmd` is installed. The README "First-time setup" section now points to it, and running the scripts manually in SSMS or Azure Data Studio is given as the fallback.

---

## Step 3: Entities and DbContext mapped to the script schema

**Prompt:** Map EF Core entities and a DbContext onto the schema from `02_create_tables.sql`.

**Developer's direction:** The SQL scripts own the schema, so EF Core only maps onto it: no migrations and no `EnsureCreated()`. Entities and the DbContext live under the single `Data/` folder.

**What the AI did:**
- `Data/Entities/`: `Claimant`, `Policy`, `Claim`, `ClaimEvent`, `ClaimDocument`, `Communication`, and `Enums.cs` (`ClaimStatus`, `ClaimType`, `LiabilityDecision`, `ClaimEventType`, `CommunicationDirection`, `RecipientType`). Everything shares the `ClaimsWorkbench.Api.Data` namespace.
- `Data/ClaimsDbContext.cs`: table names, max lengths, unique indexes and delete behaviour match the script. Enums are stored by name to match the CHECK constraints, money is `DECIMAL(18,2)` and timestamps are `DATETIME2(0)`.
- `Claim.Version` is configured as the concurrency token. EF adds `WHERE Version = @original` to every update, so a stale write throws `DbUpdateConcurrencyException`. Step 5 turns that into a 409.
- `appsettings.json` holds the connection string to `(localdb)\MSSQLLocalDB`, database `ClaimsWorkbench`.
- `Program.cs` registers the DbContext and runs a **read-only** startup check. If the API can't connect, it logs a warning telling the reviewer to run `database\setup-db.cmd`. It never creates anything.

**Design choices the AI proposed:**
| Choice | Reason |
|---|---|
| Claimant reached through `Claim → Policy → Claimant`, not a second FK on Claims | Matches the schema and avoids storing the claimant twice |
| `DateOnly` for incident and policy dates | The columns are `DATE` with no time part |
| A UTC converter on every `DateTime` | SQL Server returns `DATETIME2` without a kind. Marking values as UTC gives the JSON a `Z` suffix, so Angular shows the correct local time |
| `Restrict` on Claimant→Policy and Policy→Claim, `Cascade` on a claim's events, documents and communications | Mirrors the FKs in the script exactly |
| No repository layer | DbContext is already the unit of work and DbSet the repository |

**Verification:** `dotnet build` passed with 0 warnings and 0 errors. The API started and logged the "run setup-db.cmd" warning as expected, because the database doesn't exist yet.

**Developer review:** Reviewed and accepted by the developer with no changes, then committed.

---

## Step 4: Claims API (list and detail)

**Prompt:** Build the read endpoints for the Claims list and Claim detail screens.

**Developer's direction:** All claim endpoints live in one `ClaimsController` under the common route prefix `api/claims`. The controller handles HTTP only and the rules live in a service. DTOs go under `Data/Dtos`.

**What the AI did:**
| Endpoint | Behaviour |
|---|---|
| `GET /api/claims` | Search (`search` matches part of the claim number, policy number or claimant name), filters (`status`, `type`, `market`), sorting (`sortBy` = claimNumber, reportedAt, status, claimant, market or estimatedAmount; `sortDir` = asc or desc) and server-side paging (`page`, `pageSize`, capped at 100). Returns `{ items, page, pageSize, totalCount, totalPages }` |
| `GET /api/claims/{id}` | Claim with claimant, policy, liability and the timeline (events, newest first). 404 if not found |
| `GET /api/claims/markets` | Distinct markets for the filter dropdown |

- `Data/Dtos/ClaimDtos.cs`: the request query object, a generic `PagedResult<T>`, list-row DTOs and detail DTOs as records.
- `Services/ClaimService.cs`: `AsNoTracking` queries that project straight into DTOs, so only the needed columns are read and there are no lazy-loading or N+1 queries.
- `Program.cs`: registers `ClaimService` and a `JsonStringEnumConverter`, so enums go over the wire as names (`"UnderReview"`).
- `ClaimsWorkbench.Api.http`: sample requests, including the 400 and 404 cases.

**Design choices the AI proposed:**
| Choice | Reason |
|---|---|
| Separate DTOs, never entities in responses | Stable JSON contract, and no navigation-property cycles |
| A whitelist of sort columns, with unknown values falling back to the default | Clients can't sort on arbitrary columns, and a bad value doesn't break the screen |
| `Id` as the final tie-breaker in every sort | Paging is stable, and rows don't jump between pages |
| `pageSize` clamped to 1–100, `page` minimum 1 | Protects the API from huge or invalid page requests |
| Invalid enum values (for example `status=NotAStatus`) rejected by model binding with a 400 ProblemDetails | `[ApiController]` provides this with no extra code |
| Timeline included in the detail response, while documents and communications get their own endpoints in step 7 | The timeline is small and always shown. The other tabs load on demand |
| `GET /api/claims/markets` added (not in the original plan) | The list's market dropdown needs the values, and hard-coding them in Angular would drift from the data |

**Known limitation:** sorting by `status` is alphabetical, because statuses are stored as strings, not in workflow order. This is acceptable for a list view.

**Verification:** `dotnet build` passed with 0 warnings and 0 errors. The endpoints have not been called yet. The `.http` file is ready for that once the database is set up.

**Developer review:** Reviewed and accepted by the developer, including the extra `GET /api/claims/markets` endpoint and the alphabetical status sort, then committed.

---

## Step 5: Status workflow, transactions and concurrency

**Prompt:** Implement status changes with the agreed transition rules, an audit event written atomically with each change, and protection against stale updates.

**Developer's direction:** One transition map is the single source of truth, and the UI only offers the moves it allows. The status update and its audit event must never be written separately. Invalid transitions and stale versions return 409, and a missing claim returns 404. The endpoint sits under the existing `api/claims` prefix.

**What the AI did:**
- `Services/ClaimStatusRules.cs`: a static transition map, with `AllowedNext`, `CanTransition`, `RequiresComment` (Rejected needs a reason, and AwaitingDocuments needs the list of documents requested) and `IsTerminal`.
- `PATCH /api/claims/{id}/status` with body `{ newStatus, comment, version }`. It returns the updated claim, with the new version and timeline, so the UI can render it directly.
- `ClaimDetailDto.AllowedNextStatuses`, computed from the rules, so the Angular dropdown never has its own copy of the workflow.
- `Services/ServiceResult.cs`: expected outcomes (`NotFound`, `Validation`, `InvalidTransition`, `StaleVersion`) are returned as values. `Controllers/ServiceResultExtensions.cs` maps them to ProblemDetails with a `code` field.
- `Services/CurrentUser.cs`: the acting user's name comes from `Workbench:CurrentUser` in `appsettings.json` ("Demo Adjuster"), because there is no authentication. With real auth, only this class would change.
- `.http` samples for each outcome: success, stale, invalid transition, missing comment, missing fields, missing claim.

**How the failure cases are handled:**
| Case | Result |
|---|---|
| Claim doesn't exist | 404 |
| `newStatus` or `version` missing, or the comment is over 1000 characters | 400. `[ApiController]` model validation returns ProblemDetails |
| Changing to Rejected or AwaitingDocuments without a comment | 400 |
| Client's `version` ≠ current version | 409, `code: StaleVersion`. Checked **before** the transition rule, because a stale client may be looking at the wrong status |
| Transition not in the map, including from Closed or Rejected | 409, `code: InvalidTransition`. The message lists the allowed moves |
| Another user saves between our read and our write | The UPDATE runs `WHERE Version = @clientVersion`, so 0 rows change. EF throws `DbUpdateConcurrencyException`, which is returned as 409 StaleVersion, and nothing is written |

**Design choices the AI proposed:**
| Choice | Reason |
|---|---|
| The claim UPDATE and event INSERT go in **one `SaveChangesAsync`**, not an explicit `BeginTransaction` | EF Core already wraps a single SaveChanges in one DB transaction, and an explicit one would add code without adding safety. An explicit transaction is still the tool if a later step needs several SaveChanges calls to be atomic |
| Set the concurrency token's `OriginalValue` to the **client's** version | The DB guard then protects against changes made both before the request and during it |
| `code` extension on 409 responses | Both 409s share a status code, but the UI must react differently: "reload" versus "choose another status" |
| Result values for expected outcomes, exceptions only for real faults | Clear control flow. Step 8 middleware handles unexpected exceptions |
| PATCH (not PUT or POST) | It is a partial update of one field |

**Verification:** `dotnet build` passed with 0 warnings and 0 errors. The endpoint has not been called yet. The `.http` file covers every case, using the seeded claims' versions.

**Developer review:**
- The developer asked the AI to explain the "comment required when rejecting" rule, because the AI had added it without it being in the plan. The AI explained the audit reason: a rejection is final, and the timeline should record why. **The developer accepted the rule and extended it:** moving a claim to **AwaitingDocuments** now also requires a comment, so the claimant knows which documents are needed. The change was one line in `ClaimStatusRules.CommentRequired`, plus two `.http` samples.
- The developer accepted relying on one atomic `SaveChangesAsync` instead of an explicit transaction.
- The rest of the step was accepted as built, then committed.

---

## Step 6: Dashboard and exposure

**Prompt:** Build the dashboard endpoints: KPI counts, outstanding exposure by market, and claims needing attention.

**Developer's direction:** All dashboard endpoints go in a single `DashboardController` under the common route prefix `api/dashboard`, with no separate small controllers. The exposure rule is outstanding = max(Estimate − Paid, 0), counting only claims that aren't Closed or Rejected.

**What the AI did:**
| Endpoint | Returns |
|---|---|
| `GET /api/dashboard/summary` | Total, open, under-review and awaiting-documents counts. A count for every status, including zeros, in workflow order. Outstanding exposure, converted to EUR, with the per-currency breakdown |
| `GET /api/dashboard/exposure` | Per market: open claims, total estimated, total paid and outstanding, plus outstanding converted to EUR, highest first |
| `GET /api/dashboard/attention` | Open claims needing action, each with every reason that applies, longest wait first |

- `Services/ExposureService.cs`: the exposure rule is the pure function `Outstanding(estimated, paid, status)`. The aggregates run in SQL (`GROUP BY` and `SUM` with a `CASE`), so the API never loads every claim into memory.
- `Services/DashboardOptions.cs`, with the `Dashboard` section in `appsettings.json`: the attention thresholds are configuration, not code. Awaiting documents > 7 days, still Submitted after 2 days, outstanding ≥ 25,000, and at most 10 rows.
- `Data/Dtos/DashboardDtos.cs`: the response records.
- `.http` samples for the three endpoints.

**Design choices the AI proposed:**
| Choice | Reason |
|---|---|
| Initially: **never sum across currencies**, report per currency only | Adding GBP to EUR directly gives a meaningless number. *Changed at developer review, see below* |
| Overpaid claims (Paid > Estimate) count as 0, not negative | Matches the agreed `max(…, 0)` rule, so one overpayment can't hide another claim's exposure |
| Attention thresholds in config | The business can tune them without a release |
| A claim appears once in the attention list, with all its reasons | Avoids duplicate rows, and the adjuster sees the full picture |
| "Days waiting" counted from `UpdatedAt` | It is set on every status change, so it equals the time in the current status. *Reviewed by the developer, see below* |
| Sorting of the small grouped results done in memory | EF Core can't translate `OrderBy` after a projection into a constructor-based record. There are only a handful of rows, one per market or currency |

**Developer review (overrides):**

1. **Currency conversion: the developer asked for exchange-rate conversion if it was simple, or a single common currency otherwise.** The AI's first version reported exposure per currency only, and had listed "no FX conversion" as a known gap. The AI judged fixed configured rates to be simple, and implemented them:
   - `Services/CurrencyConverter.cs` plus a `Currency` section in `appsettings.json`: `ReportingCurrency: "EUR"`, with `Rates: { "GBP": 1.17 }` (1 GBP = 1.17 EUR; fixed and indicative). EUR was chosen as the reporting currency because 5 of the 6 markets use it.
   - SQL still groups sums by currency. Each currency total is converted and then added, so no raw GBP + EUR addition ever happens.
   - Summary: `OutstandingExposure` is now a single EUR total, and `OutstandingByCurrency` keeps the original GBP and EUR figures, so the conversion is transparent.
   - Exposure by market: adds `OutstandingReporting`, and markets are ranked by the converted amount, so a GBP market and a EUR market compare fairly.
   - Attention: the high-value threshold (25,000) is now measured in EUR. SQL uses a safe pre-filter (the lowest local amount that could reach 25,000 EUR in any currency), and the exact converted check runs in memory.
   - A missing rate gives a clear error ("No exchange rate configured for 'X'…"). A rate of zero or below fails at startup.
   - Remaining gap: no live or historical FX rates. Only `CurrencyConverter` would change to add a rate provider.

2. **"Days waiting": the developer asked whether it was redundant, and to remove it if so.** The AI checked and found it **not redundant**:
   - it is the sort key for the attention list,
   - it is the only age figure on high-value rows, whose reasons text has no day count,
   - it costs nothing, because it comes from `UpdatedAt` with no extra query.

   It was kept, and renamed from `DaysSinceLastUpdate` to **`DaysInStatus`**, which says what it measures. This holds because only a status change updates a claim row. Documents and communications (step 7) go in their own tables and must not touch `Claims.UpdatedAt`.

**Expected results with the seed data** (for the developer to check when running against the DB):
- Outstanding exposure: **EUR 92,425** in total, made up of **GBP 22,500** (= EUR 26,325, from CLM-0001 and CLM-0002) and **EUR 66,100**. Closed CLM-0006 and Rejected CLM-0007 are excluded.
- Market ranking by converted outstanding: Spain 43,500 → United Kingdom 26,325 → France 7,000 → Netherlands 6,400 → Germany 4,800 → Ireland 4,400 (all EUR).
- Needs attention, unchanged: CLM-0003 (awaiting documents 12 days), CLM-0010 (awaiting documents 8 days), CLM-0009 (not picked up for 3 days), CLM-0008 (high value, 42,000 EUR). CLM-0002 (GBP 18,000 = EUR 21,060) stays below the threshold.

**Verification:** `dotnet build` passed with 0 warnings and 0 errors after the changes. The endpoints have not been called yet.

The developer reviewed and accepted both changes, then committed the step.

---

## Step 7: Documents and communications

**Prompt:** Add document upload, list and download with size and type limits, and communications with the claimant and a fixed list of partner repairers.

**Developer's direction:** Documents and communications are claim sub-resources, so they go in `ClaimsController` under `api/claims/{id}/...`, not in a separate controller. Files are stored locally in `uploads/` under GUID names. The "Days in status" figure agreed in step 6 must stay correct, so these features must not touch the claim row.

**What the AI did:**
| Endpoint | Behaviour |
|---|---|
| `GET /api/claims/{id}/documents` | Metadata, newest first. The stored GUID name is never exposed |
| `POST /api/claims/{id}/documents` | `multipart/form-data`, field `file`. 201 with the new document, 400 for no file, too large or a disallowed type, 404 if the claim doesn't exist |
| `GET /api/claims/{id}/documents/{documentId}` | Streams the file with its original name. 404 if the row or the file is missing |
| `GET /api/claims/{id}/communications` | Messages, newest first |
| `POST /api/claims/{id}/communications` | `{ direction, recipientType, repairerName?, subject, body }`. 201 |
| `GET /api/claims/repairers?market=` | The fixed partner-repairer list, one per market |

- `Services/DocumentService.cs` and `Services/DocumentOptions.cs`, with a `Documents` section in `appsettings.json`: 10 MB limit, and allowed types `.pdf .jpg .jpeg .png .doc .docx .txt`.
- `Services/CommunicationService.cs`, `Services/PartnerRepairers.cs`.
- `Data/Dtos/DocumentDtos.cs`, `Data/Dtos/CommunicationDtos.cs`.
- Each upload and message also writes a timeline event (`DocumentUploaded` or `CommunicationLogged`) in the **same SaveChanges** as its own row.
- `.http` samples: an upload (including a rejected `.exe`), a download, claimant and repairer messages, a wrong-market repairer, and an inbound message.

**How failures are handled:**
| Risk | Handling |
|---|---|
| Path traversal or a malicious file name | The file is stored as `{guid}{ext}`. `Path.GetFileName` strips any folder in the client's name, and the original name is kept only as metadata |
| A spoofed content type | The content type is derived from the extension on the server, not taken from the client |
| The DB save fails after the file is written | The file is deleted again, then the error is re-thrown. No orphaned files and no rows pointing at nothing |
| The row exists but the file is missing | 404 with a clear message, and logged as an error for ops |
| Messages to arbitrary recipients | The server sets the recipient. For Claimant it uses the claim's own claimant. For Repairer the name must be a partner in **the claim's market** |

**Design choices the AI proposed:**
| Choice | Reason |
|---|---|
| Uploads and messages **don't** change `Claims.UpdatedAt` or `Version` | Attaching a photo shouldn't cause a 409 for someone editing the status, and step 6's `DaysInStatus` (based on `UpdatedAt`) stays correct |
| Communications are **logged, not sent** | There's no mail server in scope. A real system would queue outbound messages and send them in the background, so the user's request never waits. Goes in README "Known gaps" |
| `Inbound` direction supported | Adjusters also need to record what they received, such as a claimant's reply |
| Partner repairers as a static list in code | The plan says "fixed list". It's small and rarely changes, and a table with an admin screen is listed as a gap |
| Repairer must match the claim's market | A Spanish repairer can't be sent a German claim |
| Extension whitelist, with no content sniffing or virus scanning | Simple and effective for the scope. Malware scanning is a known gap, best done asynchronously behind a queue |

**Verification:** `dotnet build` passed with 0 warnings and 0 errors. The endpoints have not been called yet.

**Developer review:** Reviewed and accepted by the developer. That includes keeping the claim's `UpdatedAt` and `Version` untouched by documents and messages, logging messages instead of sending them, the extra Inbound direction, and leaving malware scanning as a known gap. The developer then committed the step.

---

## Step 8: Error-handling middleware and CORS

**Prompt:** Add global error handling that always returns ProblemDetails, and CORS for the Angular app. No Swagger.

**Developer's direction:** Every error must come back as ProblemDetails. CORS must allow the Angular dev server on `:4200`. Swagger stays out, because of the Swashbuckle `TypeLoadException` the developer hit before. The `.http` file is the hands-on API reference.

**What the AI did:**
- `Middleware/GlobalExceptionHandler.cs`: an `IExceptionHandler`, registered with `AddExceptionHandler` and `UseExceptionHandler` (the built-in .NET exception middleware, so no hand-rolled try/catch middleware). It maps:

  | Exception | Response |
  |---|---|
  | `DbUpdateConcurrencyException` | 409, `code: StaleVersion`. A backstop, in case a write path forgets to catch it |
  | `SqlException` | 503, `code: DatabaseUnavailable`, with the hint "run `database\setup-db.cmd`" |
  | `BadHttpRequestException` | Its own status, for example 400 for a malformed body or 413 for one that is too large |
  | `OperationCanceledException` (client disconnected) | Logged at Information, with no body |
  | Anything else | 500, `code: ServerError`. The exception message is shown in Development only, and production gets a generic message |

- `AddProblemDetails` with `CustomizeProblemDetails` adds a **`traceId`** to every ProblemDetails. The same `traceId` is added in `ServiceResultExtensions`, so the 404 and 409 responses from services match the exception and framework errors.
- `UseStatusCodePages()`: bodiless errors such as an unknown route (404) or the wrong method (405) also return ProblemDetails.
- CORS policy `Frontend`: origins come from `Cors:AllowedOrigins` in `appsettings.json` (`http://localhost:4200`), with only `GET`, `POST` and `PATCH` allowed. It **exposes `Content-Disposition`**, so Angular can read the download file name.
- Pipeline order is documented in `Program.cs`: exception handler, then status code pages, then CORS, then controllers.
- `.http` samples: unknown route, wrong method, malformed JSON.

**Design choices the AI proposed:**
| Choice | Reason |
|---|---|
| Built-in `IExceptionHandler` instead of a custom middleware class | The current .NET pattern. It integrates with `IProblemDetailsService`, and there's less code to get wrong |
| Expected failures stay as `ServiceResult` values, and the handler only deals with real faults | Clear separation. The handler logs at Error only for real 5xx faults, so the logs stay useful |
| `traceId` on every error | A user can quote it, and support can find the exact log entry |
| No exception details outside Development | Avoids leaking internals in production |
| CORS origins in config and methods whitelisted, with no `AllowAnyOrigin` | Least privilege. Adding a deployed front-end URL is a config change |
| Swagger not added; `.http` file instead | Developer decision. It avoids the Swashbuckle and .NET version conflict entirely, and the file works in VS Code and Visual Studio |

**Verification:** `dotnet build` passed with 0 warnings and 0 errors. The API was not run in this step.

**Developer review:** Accepted by the developer and committed.

---

## Step 9: Angular core (models, API services, error interceptor, routes)

**Prompt:** Set up the Angular foundation for the screens: typed models, API clients, central error handling and routing.

**Developer's direction:** Keep it simple: services plus component state, and no NgRx. The UI must not hold its own copy of the business rules. The API client layout mirrors the two backend controllers.

**What the AI did:**
| File | Purpose |
|---|---|
| `src/environments/environment.ts` | `apiBaseUrl: http://localhost:5005/api` |
| `core/models/claim.models.ts`, `dashboard.models.ts` | TypeScript mirrors of every API DTO. Enums are string unions, because the API sends names |
| `core/models/api-error.ts` | `ApiError`, the one error shape components handle, plus `isStaleVersion()` |
| `core/http/error.interceptor.ts` | Turns every failed call into an `ApiError`: ProblemDetails (title, detail, `code`, `traceId`, field errors), status 0 ("Cannot reach the Claims API", with a hint), or anything else |
| `core/api/claims-api.service.ts` | One method per `api/claims` endpoint: search, detail, status change, markets, repairers, documents (upload via `FormData`, download as a Blob using the `Content-Disposition` file name), communications |
| `core/api/dashboard-api.service.ts` | The three `api/dashboard` endpoints |
| `core/status-display.ts`, `shared/status-badge.ts` | Status labels and Bootstrap badge colours, as a reusable `<app-status-badge>` |
| `app.routes.ts` | `/dashboard`, `/claims`, `/claims/:id`, all lazy-loaded. `''` and unknown paths redirect to the dashboard |
| `app.config.ts` | `provideHttpClient(withInterceptors([errorInterceptor]))`, plus `withComponentInputBinding()`, so `:id` arrives as a component input |
| `app.html` / `app.ts` | Navbar with Dashboard and Claims links (`routerLinkActive`) |
| `features/...` | Placeholder page components for step 10 |

**Design choices the AI proposed:**
| Choice | Reason |
|---|---|
| The interceptor **normalises errors but doesn't display them** | Each screen decides how to show an error. A stale-version 409 needs a "reload" prompt, not a generic toast |
| `allowedNextStatuses` comes from the API, with no transition map in Angular | One source of truth (`ClaimStatusRules`) |
| `COMMENT_REQUIRED` is mirrored in the UI for display only | It is used just to mark the comment box as required. The server still enforces the rule |
| Two API services, matching the two controllers | Easy to trace from a screen to its endpoint |
| Lazy-loaded routes, standalone components, signal inputs | Current Angular defaults, with a small initial bundle |
| Empty query values left out of requests | The API then applies its own defaults (sort, page size) |

**Change to step 1:** Bootstrap was imported through Sass (`@import "bootstrap/scss/bootstrap"`), which gives a Sass deprecation warning on every build. The AI switched it to the prebuilt `bootstrap.min.css` in `angular.json` "styles". The look is the same, the build has no warnings, and it compiles faster.

**Verification:** `ng build` passed with no errors and no warnings. The app hasn't been run in a browser yet, because the screens are placeholders until step 10.

**Developer review:** Accepted. **The developer also suggested UI style changes for step 10:** quick-filter status chips with counts above the claims table, a Last Updated column (sortable) in the claims list, coloured accents on the dashboard KPI cards with a 'Pending' label, and a workflow stepper on the claim detail header.

---

## Step 10: Angular screens (Dashboard, Claims list, Claim detail)

**Prompt:** Build the three screens on top of the step 9 core, including the UI style changes the developer suggested.

**Developer's direction:** A simple hand-built Bootstrap UI with no charts, no sidebar and no extra pages. **The developer suggested these UI style changes**, and they were implemented:
- Quick-filter **status chips with counts** above the claims table
- A **Last Updated** column in the claims list, sortable
- **Coloured accents on the dashboard KPI cards**, with a **"Pending"** label for awaiting documents
- A **workflow stepper** on the claim detail header

**What the AI did:**
| Screen | Contents |
|---|---|
| Dashboard | KPI cards (Total, Open, Under review, Pending, Outstanding exposure in EUR with the GBP and EUR breakdown), a "Needs attention" table with reasons and days, and exposure by market (local currency, plus EUR for non-EUR markets). Refresh button |
| Claims list | Status chips (counts reuse `GET /api/dashboard/summary`), a debounced search (300 ms), type and market dropdowns, sortable headers (claim no., claimant, market, reported, estimated, status, last updated), a striped table with status badges, a pager, and opening a row with a click or Enter |
| Claim detail | Header with the claim number, badge and version, then the workflow stepper. AwaitingDocuments and Rejected show at the review step, with Rejected in red. The "Change status" form offers only `allowedNextStatuses`, marks the comment as required for Rejected and AwaitingDocuments, and disables while saving. Cards for Overview, Claimant, Policy and Liability. Tabs for Timeline, Documents (upload, list, download) and Communications (sent or received, claimant or a partner repairer from the claim's market) |

- Shared `<app-error-alert>` shows an `ApiError` with its trace id and an optional Retry button.
- **Backend change:** `UpdatedAt` added to the list DTO, and an `updatedAt` sort option, for the Last Updated column.

**How failures show in the UI:**
| Case | UI behaviour |
|---|---|
| Loading | Spinner, and the list table dims while reloading |
| Any API error | Red alert with the message, detail and trace id, plus Retry where it makes sense |
| 409 StaleVersion on a status change | "Claim was updated by someone else – reload", with a **Reload** button that fetches the latest claim and clears the form |
| 409 InvalidTransition or 400 | The server's message is shown inline, and the form keeps the user's input |
| Upload or message saved | The tab reloads its list and the parent reloads the claim, so new timeline events appear. All state comes from the server |

**Small fixes during the step:**
- `ng build` warned that the initial bundle (543 kB) was over the default 500 kB budget. **The AI first raised the budget to 700 kB. The developer rejected that workaround** and asked for the CSS to be reduced instead, starting with removing the KPI styling. The AI measured the bundle first:
  - Bootstrap's full CSS was 231 kB of the initial bundle.
  - The KPI styles are in the lazy-loaded dashboard chunk, so they don't count towards the budget at all. Removing them would have changed nothing.
- **The developer chose to import only the Bootstrap parts the app uses**: grid, tables, forms, buttons, nav and navbar, cards, pagination, badges, alerts, spinners, helpers and utilities. This is done in `styles.scss`, and Bootstrap's own Sass deprecation warnings are silenced in `angular.json`.
  - Result: the styles went from **231 kB to 163 kB**, and the initial bundle from **543 kB to 475 kB**. The 500 kB budget is restored, and the look is unchanged.
  - The KPI styling was kept.

**Verification:** `dotnet build` and `ng build` passed, with no errors and no warnings. The screens have not been tried in a browser yet, because that needs the API running against the seeded database.

**Developer review:** Accepted after the Bootstrap trim, then committed.

---

## Step 11: README and journal

**Prompt:** Finish the README (setup, API contract, design decisions, known gaps) and the journal.

**Developer's direction:** Setup must stay the one-command `setup-db.cmd` from step 2. Missing tests are listed honestly as a known gap, with a note on what to test first.

**What the AI did:**
- `README.md`: overview, prerequisites, first-time DB setup, run steps, a configuration table, the full API contract (both controllers, plus the error statuses with their `code` values), key design decisions, sync vs async, and known gaps with next steps.
- This journal: review outcomes recorded for every step, plus the reflection below.

**Developer review:** Reviewed, then verified end to end by the developer (see "Developer testing and fixes" below).

---

## Developer testing and fixes (end-to-end run)

The developer ran the application against the seeded database and verified it. The issues found and the changes requested were:

| # | Found or requested by the developer | Cause or decision | Fix |
|---|---|---|---|
| 1 | `setup-db.cmd` failed with *"Named Pipes Provider: Could not open a connection to SQL Server [121]"* | The local LocalDB instance reported "Running" but was hung. The scripts were not at fault | The AI suggested a force restart (`sqllocaldb stop MSSQLLocalDB -k`, then `start`), with a separate new instance as the fallback. The restart worked, and all three scripts ran. Added to the README as a troubleshooting note |
| 2 | **Status chips on the claims list always showed 0**, even though claims were listed | The chips took their counts from a second request (`/api/dashboard/summary`), and the code silently ignored that request's errors. One hidden failure left every chip at 0 | `GET /api/claims` now returns its own `statusCounts`, so the chips load with the table that already works. The counts now also follow the search, type and market filters. The separate request was removed |
| 3 | "Needs attention" headings **"Why" and "Days" weren't meaningful** | Developer request | Renamed to **"Reason for attention"** and **"Pending from"**. Values show units ("12 days"), with a tooltip "Days since the claim last changed status". The column is centred. The AI had first proposed "Days in status" and then "Pending for", and the developer chose the final wording |
| 4 | Exposure-by-market table alignment | Developer request | Open claims and Outstanding centred, Market kept left-aligned. "Open" renamed to "Open claims" |

**Lesson recorded:** swallowing errors on a secondary request hid a real failure (fix 2). Screens now either surface API errors or don't depend on a second request for the same data.

After these fixes, the developer verified the application end to end.

---

## Reflection

**How the work was split.** The developer guided and designed the architecture at every step. They:
- chose the stack and the delivery process: step by step, with a review and their own commit after each step,
- moved the schema from EF migrations to hand-written SQL scripts, and reviewer setup to a single setup script,
- removed Swagger,
- consolidated the controllers by screen, with shared route prefixes,
- put entities, DTOs and the DbContext under one `Data/` folder,
- flattened the repo layout,
- extended the required-comment rule to AwaitingDocuments,
- asked for currency conversion,
- questioned whether "days waiting" was redundant,
- suggested the UI style changes,
- rejected a bundle-budget workaround in favour of really reducing the CSS,
- and tested the app end to end, finding the zero-count chips bug and refining the dashboard wording and layout.

The AI proposed implementation options, wrote the code within that direction, and explained trade-offs when asked.

**Where the AI was useful:**
- scaffolding and boilerplate (entities, DTOs, typed Angular models and services),
- keeping the SQL constraints, C# enums and TypeScript unions consistent,
- laying out alternatives for decisions such as the DB setup options,
- catching version-mismatch problems early (EF Core 11 on .NET 10).

**Where AI suggestions were corrected or overridden:**
- auto-migrate and seed on startup, replaced by scripts,
- Swashbuckle, removed,
- several small controllers, consolidated,
- reporting per currency only, replaced by conversion,
- raising the bundle budget, replaced by trimming Bootstrap,
- and a self-added rule, the required comment, that had to be explained and then justified before it was kept.

**Verification honesty:** every step was checked with `dotnet build` and `ng build`, and the database scripts were syntax-checked. End-to-end behaviour against the seeded database was verified by the developer, who found the issues fixed in "Developer testing and fixes" above.

---

## Change: "Awaiting repair" renamed to "Awaiting payment"

**Developer request:** The developer asked what "Awaiting repair" meant, then decided the status after approval should be **Awaiting payment** (approved, with settlement payment still due) rather than Awaiting repair.

**What changed:**
- The workflow is now `Approved → AwaitingPayment → Closed`, and `Approved → Closed` is still allowed for an immediate settlement.
- The status was renamed everywhere it appears:
  - the CHECK constraint in `02_create_tables.sql`,
  - the seed data and its event comments, reworded for the payment stage, e.g. "Interim payment made; balance pending",
  - the C# `ClaimStatus` enum and `ClaimStatusRules`,
  - the TypeScript union, the labels and badges, and the claim-detail stepper.
- The status still counts as **open**, so it still contributes to outstanding exposure.

**Impact:** the existing database holds the old value, so `database\setup-db.cmd` must be re-run. That resets and re-seeds the data.

**Follow-up request: flag stalled payments.** The developer added a "Needs attention" rule: flag a claim that has been **Awaiting payment for more than N days** (default **7**). It works the same way as the awaiting-documents rule:
- a new setting, `Dashboard:AwaitingPaymentDays`, in config,
- the SQL pre-filter in `ExposureService.GetAttentionAsync`,
- the reason text "Awaiting payment for N days".

With the seed data, CLM-2026-0005 (awaiting payment for 8 days) is now flagged, so "Needs attention" shows **5** claims. CLM-2026-0011 (6 days) is not flagged. The README configuration row and the design document were updated.
