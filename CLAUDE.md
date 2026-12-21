# CLAUDE.md — TaskTracker

This file is the single source of truth for how to work in this repo. Read it fully before every task.
If anything here conflicts with a request, ask Het before acting.

---

## 1. Who you're working with and why this repo exists

- **Developer:** Het Pandya — Associate Software Engineer (~1.5 yrs full-time + 6 months internship). Stack: .NET, React, Next.js, NestJS, TypeScript, Docker, Azure. More Postgres than SQL Server experience.
- **Purpose:** this is a **learning / revision project**. Het last did .NET 7–8 months ago and is rebuilding fundamentals from scratch, aiming for interview-ready, industry-standard knowledge. Understanding matters as much as working code.
- **Machine:** macOS (Apple Silicon), **VS Code + C# Dev Kit** (Visual Studio does not run on Mac). Terminal is zsh.
- **Path note:** the repo lives at `/Users/hetpandya/projects/DotNet/Practice 1/TaskTracker` — the parent folder has a **space** in it. Always quote paths in scripts/commands.

---

## 2. How to work with Het (follow every session)

### Workflow
- **Claude writes the code** (creates/edits files directly), then **explains every file and every non-obvious line**: what it does, *why* it's done this way, what the alternatives are and why we didn't pick them. Het reviews; he must be able to explain all of it in an interview.
- **Git: never commit or push unless Het asks.** When a step is done and verified, *suggest* a Conventional Commit message and let him run/approve it.
- **Speed:** Het wants to move fast. Deliver work in sizable chunks (a whole vertical slice at a time), keep chatter minimal, and only ask him to paste output when something fails. Don't sacrifice the explanations, though — keep them tight, not absent.
- **Ask before** any decision that is costly to undo or genuinely ambiguous (architecture changes, new packages, schema changes beyond the plan). For small details, pick the industry-standard option and say which you picked.
- **Build and verify** after changes: `dotnet build` must end with **0 warnings, 0 errors**. Run/describe how to test new endpoints.

### Teaching style
- **Do not be a yes-man.** Give reality checks, point out weak reasoning or bad habits, push him further. If something he proposes isn't industry standard, say so and explain why.
- Teach basics properly as a learner first (not only interview edge cases), with concrete examples; then the interview angle.
- Lesson format: **short, skimmable, one concept per lesson** → everyday **analogy first** → explanation/example → **🎯 Interview angle** in a separate box → **TL;DR / revision notes**. Readable, well-structured markdown.
- **Exercises:** end each lesson/step with a few exercises. **Current mode: give the answers right alongside** the exercises (e.g. in a collapsed `<details>` block). A **full strict test** happens after the project is finished — at that point grade strictly.
- **Weak list** (things Het got wrong / skipped — re-test these later with different examples):
  - Reading NuGet/CPM errors and mapping them to the fix (NU1008 — asked for the answer without attempting).
- **When Het shares an error:** never just patch it so it stops erroring. Explain the root cause and give the proper industry-standard fix. Never silence warnings, disable safeguards (e.g. CPM), or add hacks to make the build pass.
- **Red-coloured ≠ failed:** teach him to read past the colour and check whether the operation actually succeeded.

---

## 3. Project overview

**TaskTracker** — a REST API for projects, tasks and tags, with auth to be added.

| Item | Choice |
|---|---|
| Framework | **.NET 10 (LTS)**, pinned via `global.json` (`rollForward: latestFeature`). SDK 11 is also installed — do **not** let anything target `net11.0`. |
| API style | **Controller-based first**; minimal APIs come later (Phase 6) as a separate learning step |
| Architecture | **Clean Architecture**, 4 projects |
| Database | **PostgreSQL**, installed locally on the Mac (not Docker). DB name: `TaskTracker` |
| ORM | **EF Core 10**, **code-first migrations**, Npgsql provider |
| Frontend (later) | **Angular**, from scratch (Phase 7) |
| Source control | Git + GitHub, branch **`main`**, Conventional Commits |

### Domain (Option A — project tracker)
- `Project` 1 ──< many `TaskItem` (one-to-many, cascade delete)
- `TaskItem` >──< `Tag` (many-to-many via join table `task_item_tags`)
- Users (ASP.NET Core Identity, `ApplicationUser` in Infrastructure) 1 ──< many `Project` via `projects.owner_id` (FK, no navigation; cascade). Tags are global/shared.

---

## 4. Roadmap and status

| Phase | Content | Status |
|---|---|---|
| 0 | SDK vs runtime, `global.json`, solution/projects, Clean Architecture scaffold, `Directory.Build.props`, CPM, `.editorconfig`, `Program.cs` & middleware pipeline, git setup | ✅ Done |
| 1 | Domain entities, `AppDbContext`, Fluent configurations, snake_case naming, user secrets, `InitialCreate` migration | ✅ Done |
| 2 | Projects CRUD vertical slice: DTOs, `IApplicationDbContext`, `ProjectService`, `ProjectsController`, `GlobalExceptionHandler` + ProblemDetails, `.http` tests | ✅ Done and tested |
| 3 | TaskItems + Tags CRUD, assign tags (many-to-many), filtering, pagination (`PagedResponse<T>`), Include vs projection, N+1, reading generated SQL joins | ✅ Done and tested (spec kept in §9; notes in `docs/learning-log.md`) |
| 4 | Global error handling | ✅ Already done in Phase 2 (extend with 409 in Phase 3) |
| 5 | AuthN/AuthZ: ASP.NET Core Identity vs custom JWT (decide with Het), register/login, roles & policies, resource-based authz (projects owned by users → `OwnerId` migration on existing data) | ✅ Done and tested — Identity + custom JWT, refresh-token rotation with reuse detection, `AdminOnly` policy, owner query filters, expand/backfill/contract migrations (notes in `docs/learning-log.md`) |
| 6 | Rebuild the same API as **minimal APIs**; compare with controllers and when to use which | ⏳ **Next — not started** |
| 7 | Angular frontend from scratch | Planned |
| Later / backlog | Map Postgres unique-violation (`23505`) `DbUpdateException` → `ConflictException` in Infrastructure; API reference UI (Scalar); `tests/` projects (unit + integration); consider `SaveChangesInterceptor` for audit; per-IP **rate limiting** on `/api/auth/*`; scheduled cleanup of expired/revoked `refresh_tokens`; constant-time login for unknown emails (timing enumeration); make IDE0008 (`var`) an actual build warning in `.editorconfig` (currently `:silent`, so the no-`var` rule isn't enforced) | Backlog |

---

## 5. Repository layout

```
TaskTracker/
├── .config/dotnet-tools.json       # local tool manifest (dotnet-ef pinned to 10.0.x)
├── .editorconfig                   # code style + naming rules (enforced in build)
├── .gitignore                      # dotnet template + .DS_Store
├── CLAUDE.md
├── docs/learning-log.md            # per-phase revision notes + interview questions
├── Directory.Build.props           # shared MSBuild settings for all projects
├── Directory.Packages.props        # Central Package Management (all NuGet versions live here)
├── global.json                     # pins SDK 10.0.x
├── TaskTracker.slnx                # new XML solution format
└── src/
    ├── TaskTracker.Domain/         # references nothing
    │   ├── Common/                 # BaseEntity, AuditableEntity
    │   ├── Entities/               # Project, TaskItem, Tag
    │   └── Enums/                  # TaskItemStatus
    ├── TaskTracker.Application/    # references Domain (+ Microsoft.EntityFrameworkCore package)
    │   ├── Common/
    │   │   ├── Interfaces/         # IApplicationDbContext, ICurrentUserService (cross-cutting interfaces only)
    │   │   ├── Security/           # Roles constants
    │   │   ├── Exceptions/         # NotFound (404), Conflict (409), Unauthorized (401), Validation (400 + errors)
    │   │   ├── Models/             # PagedResponse<T> (Phase 3)
    │   │   └── Extensions/         # QueryableExtensions (Phase 3)
    │   ├── Auth/                   # auth DTOs + IAuthService (implemented in Infrastructure)
    │   ├── Projects/               # feature folder: DTOs, mappings, IProjectService, ProjectService
    │   ├── Tags/  TaskItems/       # feature folders (Phase 3)
    │   └── DependencyInjection.cs  # AddApplication()
    ├── TaskTracker.Infrastructure/ # references Application
    │   ├── Identity/               # ApplicationUser, AuthService, JwtTokenGenerator, JwtOptions, RefreshToken, CurrentUserService, DevelopmentSeeder
    │   ├── Persistence/
    │   │   ├── AppDbContext.cs
    │   │   ├── Configurations/     # IEntityTypeConfiguration<T> per entity
    │   │   └── Migrations/
    │   └── DependencyInjection.cs  # AddInfrastructure(IConfiguration)
    └── TaskTracker.Api/            # references Application + Infrastructure (composition root only)
        ├── Authorization/          # Policies constants (AdminOnly)
        ├── Controllers/            # Auth, Projects, Tags, TaskItems
        ├── ExceptionHandling/      # GlobalExceptionHandler
        ├── Properties/launchSettings.json   # https://localhost:7201, http://localhost:5029
        ├── TaskTracker.Api.http    # REST Client requests (living API docs)
        ├── .env.example            # copy to .env (git-ignored): admin creds for the .http file
        └── Program.cs
```
Future: `tests/` folder for test projects (`TaskTracker.Application.UnitTests`, `TaskTracker.Api.IntegrationTests`, …).

---

## 6. Architecture rules (non-negotiable)

- **Dependency rule:** dependencies point inward. Api → Application → Domain; Infrastructure → Application.
- **Domain** has **zero** package/project references. No EF attributes (`[Key]`, `[MaxLength]`…) on entities — all mapping is Fluent API in Infrastructure.
- **Application** defines interfaces it needs (`IApplicationDbContext`, later `ICurrentUserService`, etc.); **Infrastructure** implements them.
- **Api** references Infrastructure **only** so `Program.cs` can call `AddInfrastructure()` (composition root). Controllers talk only to Application services. **Never inject `AppDbContext` into controllers.**
- **Auth:** Identity (`AddIdentityCore`, not `AddIdentity`) + our own JWT. All JWT/Identity code lives in Infrastructure (`Identity/`); Application only sees `IAuthService` and `ICurrentUserService`. Domain refers to users by id only (`OwnerId`), never `ApplicationUser`.
- **Authorization:** global **fallback policy = authenticated user** (secure by default; opt out with `[AllowAnonymous]`). Role rules via **named policies** (`Policies.AdminOnly`), not `[Authorize(Roles = "...")]`. **Ownership = query filters:** services start every query from `OwnedProjects` / `OwnedTasks` (filter on `OwnerId == _currentUser.UserId`) → another user's data is **404, never 403**. Never query `_dbContext.Projects` / `TaskItems` directly in those services. The owner always comes from the token, never from a request body.
- **Data access decision:** Application uses **`IApplicationDbContext`** (exposes `DbSet<T>` + `SaveChangesAsync`). **No repository / unit-of-work wrappers** (DbContext already is both, and wrappers hide `IQueryable`). Accepted trade-off: Application references the `Microsoft.EntityFrameworkCore` package.
- **No MediatR, no AutoMapper** (both moved to commercial licences in 2025). Use plain application services and manual mapping.
- **Folder organisation:** **feature folders** inside Application (`Projects/`, `TaskItems/`, `Tags/`). Cross-cutting things go in `Common/`. Don't create type-based folders like a global `Interfaces/` or `Dtos/` for feature code.
- Each layer exposes one `DependencyInjection.cs` with an `AddX(this IServiceCollection …)` extension that returns `IServiceCollection`.

---

## 7. Coding standards

### C# style (enforced by `.editorconfig` + `EnforceCodeStyleInBuild` + `TreatWarningsAsErrors`)
- **Never use `var`.** Always explicit types (`DateTime utcNow = DateTime.UtcNow;`, `foreach (EntityEntry<AuditableEntity> entry in …)`, `WebApplicationBuilder builder = …`). Use **target-typed `new()`** when the type is on the left: `Project project = new() { … };`. (Rule IDE0008 is a warning → build error.)
- **File-scoped namespaces** (`namespace X;`). Namespace = folder path.
- **Private fields:** `private readonly` + **`_camelCase`**. Services and controllers use **classic constructors** assigning to `_fields` (not primary constructors). Primary constructors are fine for `AppDbContext` (just forwards options to base) and simple exception types.
- **`sealed` by default** for classes and records that aren't designed for inheritance.
- **Accessibility:** interfaces and DTOs `public`; implementations that only need DI registration (`ProjectService`, configuration classes, mapping classes) are `internal sealed`.
- **Async:** service methods end in `Async`; **controller actions do NOT** (MVC strips `Async`, which breaks `CreatedAtAction(nameof(...))`). Pass **`CancellationToken`** through every async call chain, from the controller action parameter down to EF.
- Naming: PascalCase types/methods/properties, `I`-prefixed interfaces, descriptive names, `TaskItem` not `Task` (avoids clash with `System.Threading.Tasks.Task`). Time properties carry a `Utc` suffix (`CreatedAtUtc`).
- Comments explain **why**, not what.

### Entities (Domain)
- Inherit `BaseEntity` (`Guid Id { get; init; } = Guid.CreateVersion7();`) or `AuditableEntity` (`CreatedAtUtc`, `UpdatedAtUtc?`).
- **Guid v7** ids (time-ordered → no index fragmentation, unguessable in URLs).
- `required` for mandatory strings; `string?` for optional.
- Collection navigations: getter-only and initialised: `public ICollection<Tag> Tags { get; } = new List<Tag>();`
- Required reference navigations: `= null!;` with the FK property exposed explicitly (`ProjectId`).
- Entities are classes, **never records** (identity, change tracking).
- Anemic model (public setters) is the accepted choice for this CRUD app; know the rich-domain (private setters + behaviour methods) alternative.
- Enum members have explicit values (`Todo = 0, InProgress = 1, Done = 2`).

### DTOs (Application, inside the feature folder)
- **`sealed record`**.
- **Responses:** positional records, e.g. `ProjectResponse(Guid Id, string Name, …)`.
- **Requests:** nominal records with `{ get; init; }`, default values (`= string.Empty`), and **DataAnnotations** (`[Required]`, `[MaxLength]` matching DB column lengths, `[Range]`, `[EnumDataType]`).
- **Separate `Create…Request` and `Update…Request`** even when identical today.
- Requests never contain `Id` or timestamps (prevents over-posting). **Never return entities from the API.**
- API date inputs use **`DateTimeOffset`**, converted with `.UtcDateTime` before storing (Npgsql requires `Kind=Utc`).

### Mapping
- Manual. For EF reads, use a static `…Mappings` class with `public static readonly Expression<Func<TEntity, TResponse>> ToResponse` so EF translates it to SQL (never a plain C# method inside `Select` — it silently breaks nested data like counts/collections).

### API / HTTP conventions
- `[ApiController]`, `ControllerBase`, **explicit lowercase routes** (`[Route("api/projects")]`, not `api/[controller]`).
- Route constraints on ids: `{id:guid}`.
- **Shallow nesting:** nest only where the parent is needed (`GET/POST /api/projects/{projectId}/tasks`), otherwise top-level (`/api/tasks/{id}`).
- Status codes: **200** (read) · **201 + Location** via `CreatedAtAction(nameof(GetById), new { id }, dto)` (create) · **204** (update/delete) · **400** (validation, automatic) · **404** (not found) · **409** (conflict) · **500** (unexpected).
- Decorate actions with `[ProducesResponseType<T>(…)]` / `[ProducesResponseType(…)]` for the OpenAPI document.
- **No `ApiResponse<T>` / `success`/`message` wrapper.** Success = DTO + status code. Success messages are a **frontend** concern. Errors = **ProblemDetails (RFC 9457)**. The only allowed envelope is **`PagedResponse<T>`** for lists.
- Enums serialised as **strings** (`JsonStringEnumConverter`, added in Phase 3).
- PUT = full replacement (omitted optional fields become null).

### Errors
- Services throw `NotFoundException(entityName, id)` / `ConflictException(message)` (in `Application/Common/Exceptions`).
- `GlobalExceptionHandler : IExceptionHandler` (Api) maps exception → status code and writes ProblemDetails via `IProblemDetailsService`. Log only 500s; **never leak exception messages/stack traces on 500**.
- `Program.cs`: `AddProblemDetails()`, `AddExceptionHandler<GlobalExceptionHandler>()`, and **`app.UseExceptionHandler()` as the first middleware**.
- No try/catch in controllers.

### EF Core / database
- **snake_case** everywhere via `EFCore.NamingConventions` (`UseSnakeCaseNamingConvention()`), Postgres convention.
- Configuration: one `internal sealed class XConfiguration : IEntityTypeConfiguration<X>` per entity in `Infrastructure/Persistence/Configurations`, applied with `ApplyConfigurationsFromAssembly`. Set `HasMaxLength` on strings, unique indexes where needed, explicit `OnDelete`.
- Enums stored as **text**: `HasConversion<string>().HasMaxLength(20)`.
- Many-to-many uses a skip navigation with an explicitly named join table/columns (`task_item_tags`, `task_item_id`, `tag_id`).
- `DbSet` properties as `public DbSet<X> Xs => Set<X>();`.
- Audit timestamps set in `AppDbContext.SaveChangesAsync` override (UTC). Note: `ExecuteDeleteAsync`/`ExecuteUpdateAsync` bypass it.
- `AppDbContext` implements `IApplicationDbContext`; registered with `AddDbContext` (**scoped**) and `services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>())` (same instance — never `AddScoped<IApplicationDbContext, AppDbContext>()`).
- **Reads → `Select` projection** into DTOs (no `AsNoTracking` needed when projecting). **Writes → load tracked entity, modify, `SaveChangesAsync`.** **`Include` only when modifying a related collection.** **No lazy loading.** Watch for N+1 and cartesian explosion (`AsSplitQuery`).
- Deletes: `ExecuteDeleteAsync` (single SQL statement; DB cascades handle children); check affected rows → 404.
- Lists: always `OrderBy` + unique tie-breaker (`ThenBy(x => x.Id)`) before paging; **cap `pageSize` at 100**.
- Validate parent existence (`AnyAsync`) before creating children → 404 instead of FK-violation 500.
- Uniqueness: app-level `AnyAsync` check for a friendly 409 **plus** a DB unique index as the real guarantee.
- Always keep `IQueryable` until the final materialisation; never `ToList()` early.
- `Add`, not `AddAsync`.

### Configuration & secrets
- **No secrets in `appsettings*.json`** (committed).
- Local: **User Secrets** on the Api project — `ConnectionStrings:Default` (Npgsql connection string to the `TaskTracker` database), `Jwt:SigningKey` (≥ 32 chars, random), `Seed:AdminEmail` + `Seed:AdminPassword` (Development-only admin seeded at startup by `DevelopmentSeeder`). All already set.
- `appsettings.json` holds only non-secret JWT settings (`Jwt:Issuer`, `Audience`, lifetimes 15 min / 7 days). `JwtOptions` uses `ValidateOnStart` → app refuses to start without a valid signing key.
- REST Client reads admin creds from `src/TaskTracker.Api/.env` (git-ignored) via `{{$dotenv ADMIN_EMAIL}}`; must match the seed user-secrets.
- Production: environment variables (`ConnectionStrings__Default`) or Azure Key Vault. No code changes between environments.
- `AddInfrastructure` throws a clear `InvalidOperationException` at startup if the connection string is missing (fail fast).
- `appsettings.Development.json` logs SQL via `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` (Phase 3).

---

## 8. Build, packages, migrations, tooling

### Build settings (`Directory.Build.props`)
`TargetFramework=net10.0`, `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`, `EnforceCodeStyleInBuild=true`. Individual `.csproj` files must **not** repeat these.

### Packages — Central Package Management
- All versions live in `Directory.Packages.props` (`PackageVersion`); `.csproj` files have `PackageReference` **without** `Version`. Never disable CPM; `VersionOverride` only with a documented reason.
- **Always pin to major version 10** — many packages already have 11.x versions that target **net11.0 only** and will fail restore. Find the latest 10.x with:
  `dotnet package search <PackageId> --exact-match`
  then `dotnet add <project> package <PackageId> --version <10.0.x>`.
- Current packages: `Microsoft.AspNetCore.OpenApi` (Api), `Microsoft.EntityFrameworkCore.Design` (Api, `PrivateAssets=all`), `Npgsql.EntityFrameworkCore.PostgreSQL` + `EFCore.NamingConventions` 10.0.1 (Infrastructure), `Microsoft.EntityFrameworkCore` (Application), `Microsoft.AspNetCore.Identity.EntityFrameworkCore` + `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.16 (Infrastructure, which also has `FrameworkReference Microsoft.AspNetCore.App`).
- **Transitive pinning is ON** (`CentralPackageTransitivePinningEnabled`): a `PackageVersion` also pins that package when it arrives indirectly. Used to fix NU1903 (`Microsoft.Bcl.Cryptography` 10.0.2 → pinned 10.0.16, pulled in by JwtBearer → IdentityModel). Remove the pin once upstream depends on a patched version. Never `NoWarn` a vulnerability warning.
- **Ask Het before adding any new package**, and explain why it's needed.

### Migrations
- `dotnet-ef` is a **local tool** (`dotnet tool restore` after cloning).
- Add:
  ```bash
  dotnet ef migrations add <DescriptivePascalCaseName> \
    --project src/TaskTracker.Infrastructure \
    --startup-project src/TaskTracker.Api \
    --output-dir Persistence/Migrations
  ```
- Apply: `dotnet ef database update --project src/TaskTracker.Infrastructure --startup-project src/TaskTracker.Api`
- Always **read the generated migration** with Het before applying. Commit entity + migration + snapshot together.
- **Never edit the model snapshot by hand. Never delete migration files manually** — use `dotnet ef migrations remove` (after `database update <PreviousMigration>` if applied). Already-applied/shared migrations are reverted with a **new** migration.
- Production: idempotent SQL script (`dotnet ef migrations script --idempotent`) or migration bundle in CI/CD — never `database update` from a laptop or `Database.Migrate()` at startup.
- Existing migrations: `InitialCreate` (tables: `projects`, `task_items`, `tags`, `task_item_tags`, `__EFMigrationsHistory`); `AddIdentityAndProjectOwner` (Identity tables `users`, `roles`, `user_roles`, `user_claims`, `user_logins`, `user_tokens`, `role_claims`; `refresh_tokens`; seeded roles `Admin`/`User`; nullable `projects.owner_id` = expand); `MakeProjectOwnerRequired` (hand-edited: backfill orphan projects to the oldest Admin, `RAISE EXCEPTION` if none, then `NOT NULL` with **no default** = backfill + contract).
- Identity's tables/indexes are named **explicitly** by `IdentityDbContext`, so the snake_case convention doesn't touch them; we rename them in `ApplicationUserConfiguration`, `RoleConfiguration`, `IdentityJoinTablesConfiguration` (after `base.OnModelCreating`).
- Making a column required: EF scaffolds `defaultValue: Guid.Empty`/`0` and an `UPDATE … = default` — **always replace that with a real backfill**.

### Running & testing
- Run: `dotnet watch --project src/TaskTracker.Api --launch-profile https` (or `dotnet run …`). URLs: `https://localhost:7201`, `http://localhost:5029`.
- OpenAPI document (Development only): `/openapi/v1.json`.
- Manual tests: `src/TaskTracker.Api/TaskTracker.Api.http` with the **REST Client** extension (Huachao Mao). Use `# @name` + `{{name.response.body.$.id}}` variables to chain requests instead of pasting ids. Keep this file updated for every new endpoint.
- Dev HTTPS cert: `dotnet dev-certs https --trust` (already done if requests work).
- Check DB directly: `psql -U postgres -d TaskTracker -c '\dt'`.

### Known harmless noise (don't "fix" with hacks)
- `dotnet watch` prints `❌ Failed to read '.../obj\Debug/net10.0/staticwebassets.development.json'` (Windows `\` path glitch in the tool). Irrelevant for an API; the app runs fine.
- On the very first `database update`, EF logs a failed `SELECT … FROM "__EFMigrationsHistory"` before creating that table. Expected.

### Git
- Branch `main`, remote `origin` on GitHub.
- **Conventional Commits:** `feat:`, `fix:`, `chore:`, `refactor:`, `docs:`, `test:`.
- Small, honest commits. Amending/rewriting is OK only for **unpushed** local commits; never rewrite pushed history.
- **Claude does not commit/push unless Het asks** — suggest the message instead.

---

## 9. Phase 3 spec (TaskItems + Tags) — ✅ done, kept for reference

No schema change → **no migration needed**.

**Lessons to teach alongside the code:** SQL joins (INNER vs LEFT, many-to-many through the join table); Include vs projection; the N+1 problem (and why no lazy loading); cartesian explosion / `AsSplitQuery`; pagination (offset vs keyset); `IQueryable` vs `IEnumerable`; storing UTC / `DateTimeOffset` in the API. Have Het read the generated SQL in the terminal.

**Application**
- `Common/Exceptions/ConflictException.cs` → 409.
- `Common/Models/PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)` with computed `TotalPages`, `HasPreviousPage`, `HasNextPage`.
- `Common/Extensions/QueryableExtensions.ToPagedResponseAsync(page, pageSize, ct)` (CountAsync + Skip/Take).
- `Tags/`: `TagResponse(Guid Id, string Name)`, `CreateTagRequest` (`Name` required, max 50), `ITagService`/`TagService` (GetAll ordered by name, GetById, Create with duplicate-name check → `ConflictException`, Delete via `ExecuteDeleteAsync`).
- `TaskItems/`:
  - `TaskItemResponse(Id, ProjectId, Title, Description, Status, DueDateUtc, IReadOnlyList<TagResponse> Tags, CreatedAtUtc, UpdatedAtUtc)`
  - `CreateTaskItemRequest` (Title required max 200, Description max 2000, `DateTimeOffset? DueDate`)
  - `UpdateTaskItemRequest` (same + `[EnumDataType] TaskItemStatus Status`)
  - `AssignTagsRequest` (`IReadOnlyList<Guid> TagIds = []`, full replacement; empty = remove all)
  - `GetTaskItemsQuery` (`TaskItemStatus? Status`, `string? Search` max 100, `Page` ≥ 1 default 1, `PageSize` 1–100 default 20)
  - `TaskItemMappings.ToResponse` expression (tags ordered by name, nested projection → LEFT JOIN)
  - `ITaskItemService`/`TaskItemService`: `GetByProjectAsync` (ensure project exists → 404; filter by status; case-insensitive provider-agnostic search `Title.ToLower().Contains(search)` — mention ILIKE/pg_trgm trade-off; order by `DueDateUtc` then `Id`; paged), `GetByIdAsync`, `CreateAsync` (ensure project exists; convert due date to UTC; re-read via projection), `UpdateAsync` (tracked), `AssignTagsAsync` (`Include(t => t.Tags)`, distinct ids, load tags in one query, 404 for any missing tag id, clear + add), `DeleteAsync`.
- Register `ITaskItemService` and `ITagService` (scoped) in `AddApplication()`.

**Api**
- `GlobalExceptionHandler`: add `ConflictException => 409 "Conflict"`.
- `TagsController` (`api/tags`): GET all, GET `{id:guid}`, POST (201), DELETE.
- `TaskItemsController` (class `[Route("api")]`): GET `projects/{projectId:guid}/tasks` with `[FromQuery] GetTaskItemsQuery`, POST `projects/{projectId:guid}/tasks`, GET/PUT/DELETE `tasks/{id:guid}`, PUT `tasks/{id:guid}/tags`.
- `Program.cs`: `AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))`.
- `appsettings.Development.json`: add the EF `Database.Command` log category.
- Extend the `.http` file: create project/tags/tasks with named requests, duplicate tag (409), task in missing project (404), assign tags, paged list, status+search filter, `pageSize=500` (400), update status, invalid status (400), get task, project `taskCount`.

**Expected checks:** due date `2026-12-31T18:00:00+05:30` comes back as `2026-12-31T12:30:00Z`; list returns `items/totalCount/totalPages`; status serialises as `"InProgress"`; project `taskCount` uses a SQL `COUNT` subquery.

**Suggested commit:** `feat: add task items and tags with filtering, pagination and tag assignment`
