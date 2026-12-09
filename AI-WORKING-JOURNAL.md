# AI Working Journal

This journal records how the AI assistant (Claude Code) was used to build the ProtectYou Claims Workbench.

**Who owned what:** the developer guided and designed the architecture at every step of implementation. They set the stack, the database approach, the project structure, the API shape and the delivery process, and they reviewed and committed each step themselves. The AI produced plans and code within that direction. Where the developer overrode or corrected an AI suggestion, the entry says so.

Each entry records the prompt or intent, what the AI suggested, what the developer decided, and why.

---

## Planning: architecture and plan review

**Prompt:** Produce an implementation plan for the Claims Workbench from the requirement and design doc.

**AI suggested:** Angular + ASP.NET Core modular monolith, SQL Server with EF Core migrations and auto-seed on startup, xUnit tests, Swagger, and the dribbble-style UI from the design mockups. It also suggested separate small controllers for dashboard, documents and communications.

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
| A simpler hand-built Bootstrap UI | Dribbble-style mockups | Keep focus on function, not visuals |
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
├── docs/
├── ClaimsWorkbench.slnx
├── global.json
├── README.md
└── AI-WORKING-JOURNAL.md
```
