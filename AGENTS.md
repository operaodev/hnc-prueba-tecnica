# AGENTS.md

.NET 10 / Blazor Server internal app with ASP.NET Core Identity, PostgreSQL and a layered
(Clean Architecture) solution. The user domain is implemented; the remaining template
pages were removed.

## Layout

- `src/HNCApp.Domain` — no project references; users, contacts and business rules. No area/department model.
- `src/HNCApp.Application` — references Domain; user/contact use cases and persistence contracts.
- `src/HNCApp.Infrastructure` — references Application + Domain; Identity, EF Core, PostgreSQL, Cloudinary, seed.
- `src/HNCApp.Web` — Blazor Server host, references Application + Infrastructure.
- `test/HNCApp.Domain.Tests` — xUnit tests for domain rules.
- `test/HNCApp.Application.Tests` — xUnit tests for application use cases.
- `test/HNCApp.Infrastructure.Tests` — xUnit tests for Identity/EF persistence.
- `test/HNCApp.Web.Tests` — bUnit component tests and Playwright E2E flows.
- Dependency direction is one-way: Web → Infrastructure → Application → Domain. Never reference Web or Infrastructure from Domain/Application.

## Layering rules

- Important logic belongs in Application: use cases, authorization checks, validation that spans aggregates, phone normalization, import orchestration, password policy and authentication eligibility.
- Infrastructure implements Application contracts: EF Core repositories, Identity stores, Cloudinary storage, CSV/XLSX readers and seed.
- Web only adapts UI: components, form binding, display formatting, navigation, confirmations and inline preview state. Do not duplicate size/MIME/format rules there.
- `ICurrentUser` is implemented in Web (`Security/CurrentUser.cs`) because it needs Blazor's `AuthenticationStateProvider`; treat it as a documented host adapter.
- `SignInManager` stays in Web (static SSR login and cookie); Application exposes only eligibility rules such as `AuthenticationService.FindActiveByEmailAsync`.

## Product rules

- Only the `Administrador` role can list, create and deactivate users.
- Roles are system roles: `Administrador`, `Supervisor`, `Empleado` (basic read-only).
- Each user has exactly one role.
- An administrator can reset another user's password without the current password.
- The owner must provide the current password to change their own password.
- Password changes rotate the Identity security stamp and invalidate the target user's sessions.
- Deactivation sets `IsActive = false` and rotates the Identity security stamp; users are never hard-deleted.
- **Do not add Area/department/branch modeling unless the user explicitly asks.** The small-company scope is roles only.
- Contacts: Admin/Supervisor full CRUD for clients and suppliers; Employee full CRUD for clients, read-only suppliers.
- Only Admin/Supervisor can change a contact's type. Employees must not convert clients to suppliers.
- Contact document: DNI 8 digits; Carnet de Extranjería 9-12 alphanumeric; unique by type + number.
- Contact phones: optional E.164; Peru `+51` plus 9 digits. Emails: optional, no duplicates. Blank entries are ignored. A contact must have at least one phone or one email. Photo optional URL.
- Contact photo upload: `ContactPhotoService` validates max 5 MB and JPEG/PNG/WebP, then `IContactPhotoStorage` uploads to Cloudinary (secure URL). Credentials come from `Cloudinary__CloudName`, `Cloudinary__ApiKey`, `Cloudinary__ApiSecret`.
- Contacts keep audit data: `CreatedByUserId`/`CreatedByName`/`CreatedAt` at creation and `UpdatedByUserId`/`UpdatedByName`/`UpdatedAt` on every edit. Audit fields are set by Application, never by the form.
- Contact persistence and UI are implemented; photos upload to Cloudinary.
- Contact import: `/contacts/import` is available to Admin/Supervisor. It analyzes CSV/XLSX into complete/incomplete rows, checks existing and repeated documents, allows inline correction, and persists selected rows through `ContactService`. Photos are attached per row as files and uploaded when adding. Reader lives in Infrastructure (`CsvHelper` + `ClosedXML`); Google Sheets direct import is pending.

## Commands

```powershell
Copy-Item .env.example .env
docker compose up -d --build --wait
docker compose up -d postgres
dotnet build HNCApp.slnx
dotnet test HNCApp.slnx
dotnet watch run --project src/HNCApp.Web
```

- Copy `.env.example` to `.env` and set `POSTGRES_PASSWORD` before using Compose.
- Full stack in Docker: `docker compose up -d --build --wait` (web on `localhost:5121`).
- Local dev: start only `postgres`, then use `dotnet watch run`.
- Use `dotnet watch run` for hot reload; `dotnet run` does not enable it.
- `dotnet test HNCApp.slnx` includes Playwright E2E in `HNCApp.Web.Tests`; it needs PostgreSQL and Edge. The fixture starts the app if needed.
- CI is `.github/workflows/ci.yml`; it runs unit/component tests with `--filter "Category!=E2E"` and E2E with `--filter "Category=E2E"`. In CI, Playwright uses Chromium via `PLAYWRIGHT_CHANNEL=chromium`.
- Blocking merges requires the GitHub ruleset check `Build and test` from workflow `CI` (shown as `CI / Build and test`); enable "Require status checks", not "Require deployments". A push workflow cannot cancel an already completed merge.

- The solution file is `HNCApp.slnx` (not `.sln`).
- Requires the .NET 10 SDK (verified with 10.0.403) and Docker for PostgreSQL 17.
- Dev URLs: http `localhost:5121`, https `localhost:7213` (Development).
- Development startup runs EF migrations and the seed (`Seed:Enabled = true`).
- Reset local DB: `docker compose down -v` then `docker compose up -d --build --wait`.

## Migrations

```powershell
dotnet ef migrations add <Name> -p src/HNCApp.Infrastructure -s src/HNCApp.Web -o Persistence/Migrations
dotnet ef database update -p src/HNCApp.Infrastructure -s src/HNCApp.Web
```

## Blazor/auth conventions

- Login is **static SSR** (no `@rendermode`) so `SignInManager` can write the cookie. Don't make `Login.razor` interactive without redesigning the flow.
- Admin user management is interactive server (`@rendermode InteractiveServer`).
- Authorization is enforced twice: page policy (`AdministratorOnly`) and `UserManagementService` via `UserAccessPolicy`.
- Cookie sessions are persistent (30 days sliding). `SecurityStampValidatorOptions.ValidationInterval` and `RevalidatingAuthenticationStateProvider` revalidate every 30 seconds; deactivation invalidates open sessions.
- Data Protection keys live in `App_Data/keys` (gitignored) so sessions survive restarts.
- Static assets use the `Assets[...]` helper in `App.razor`; don't hand-edit vendored Bootstrap/Blazor files.

## Dev seed

| Email | Role | Password |
| --- | --- | --- |
| `admin@hnc.local` | Administrador | `Admin123!` |
| `supervisor@hnc.local` | Supervisor | `Ventas123!` |
| `empleado@hnc.local` | Empleado | `Ventas123!` |
| `empleado2@hnc.local` | Empleado | `Ventas123!` |

Seed is idempotent and does not reactivate deactivated users.
