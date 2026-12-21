# TaskTracker — Learning log

Revision notes and interview questions, one section per phase. Skim the TL;DRs before an interview;
answer the questions out loud without looking, then check.

---

## Phase 3 — TaskItems + Tags (joins, projection, N+1, pagination)

**Built:** Tags CRUD, TaskItems CRUD nested under projects, tag assignment (many-to-many, full replacement),
status filter + case-insensitive search, offset pagination with `PagedResponse<T>`, 409 via `ConflictException`,
enums as strings, SQL logging in Development.
**Verified:** 2026-12-21 — 54/54 automated checks against the running API + generated SQL confirmed in logs.

### Revision notes

**1. SQL joins**
- `INNER JOIN` = only rows with a match on both sides. `LEFT JOIN` = every left row; right side NULL when no match.
- Many-to-many = two hops through the join table: `task_items → task_item_tags → tags`.
- Joins multiply rows: a task with 3 tags comes back as 3 rows; EF stitches them back into one object.
- Projecting `t.Tags` gives a `LEFT JOIN` so untagged tasks still appear (with `tags: []`).

**2. Include vs projection**
- Reads → `Select` into a DTO via an `Expression<Func<TEntity, TDto>>`: only needed columns, no tracking, no `AsNoTracking` needed.
- Writes on related data → `Include` (tracked). We use it only in `AssignTagsAsync`, because EF must know the
  current tags to compute the join-table INSERTs/DELETEs.
- A plain C# method inside `Select` can't be translated: nested data silently breaks or runs client-side.

**3. N+1**
- 1 query for the list + 1 per item, usually hidden by lazy loading inside a loop. We have lazy loading **off**.
- Fix: one projected query (JOIN), or one `WHERE id = ANY(@ids)` query for a batch of ids (as in AssignTags).
- Detect it: SQL logging (`Microsoft.EntityFrameworkCore.Database.Command: Information`), count queries per request.

**4. Cartesian explosion / AsSplitQuery**
- Two *sibling* collection joins multiply each other: 50 tasks × 20 members = 1,000 rows.
- `AsSplitQuery()` = one SQL query per collection: no multiplication, but more round-trips and no consistent snapshot.
- One collection (our case) → single query is correct.

**5. Pagination**
- Offset: `ORDER BY ... LIMIT n OFFSET k` — simple, supports "page N", cost grows with offset, rows can shift between pages.
- Keyset: `WHERE (due_date, id) > (@lastDue, @lastId) LIMIT n` — fast at any depth, only next/previous.
- Always `OrderBy` + unique tie-breaker (`ThenBy(Id)`) or pages overlap/skip. Cap `pageSize` (100).
- With a collection projection, EF pages tasks in a **subquery first**, then LEFT JOINs tags — so `LIMIT` counts tasks, not tag rows.
- `totalCount` is a separate `SELECT count(*)` — a second round-trip, can be expensive on huge tables.
- Postgres sorts NULLs **last** in ASC; SQL Server sorts them **first**.

**6. IQueryable vs IEnumerable**
- `IQueryable` = expression tree → provider translates to SQL. `IEnumerable` = in-memory delegates.
- The switch happens silently at `ToList()`, `AsEnumerable()`, `foreach`. Filtering after it = loaded too much.
- Enumerating a query twice runs it twice.

**7. UTC / DateTimeOffset**
- API accepts `DateTimeOffset` (offset is explicit) → `.UtcDateTime` (Kind=Utc, required by Npgsql for `timestamptz`) → stored as UTC → returned with `Z`.
- `timestamptz` does **not** store the offset; it normalises to UTC.
- Never `DateTime.Now` on a server. Exception: future local events (store local time + time zone ID).

**8. API details from this phase**
- 409 Conflict for duplicate names: app-level `AnyAsync` check (friendly message) + unique index (real guarantee; concurrent requests can still race → backlog: map Postgres `23505`).
- Validate parent exists (`AnyAsync`) before inserting a child → 404, not an FK-violation 500.
- `[EnumDataType]` is needed even with `JsonStringEnumConverter`: integers like `99` are accepted otherwise.
- `PUT /tasks/{id}/tags` = idempotent full replacement; `[]` removes all.
- Shallow nesting: `/projects/{projectId}/tasks` for list/create, `/tasks/{id}` for everything else.
- Changing only a many-to-many link doesn't mark the parent row Modified → `UpdatedAtUtc` not bumped.

**9. Bugs fixed after Phase 3 (lessons)**
- DTO `[MaxLength]` must equal the column's `HasMaxLength`. Project description allowed 1000 but the column is
  `varchar(500)` → Postgres `22001 value too long` → 500. Validation that is looser than the DB is not validation.
- `AllowInputFormatterExceptionMessages = false`: malformed JSON returns "The input was not valid." instead of the
  serializer message, which exposed internal type names. Small information disclosure — still worth closing.

### Interview questions

1. Explain INNER vs LEFT JOIN with an example. Which one does EF generate for a collection projection, and why?
2. How is a many-to-many relationship stored in a relational database? Write the SQL to get all tags of one task.
3. When do you use `Include` and when do you use `Select` projection? What does each cost?
4. What is the N+1 problem? How do you detect it and how do you fix it? Why is lazy loading dangerous here?
5. What is cartesian explosion? When would you use `AsSplitQuery`, and what are its downsides?
6. Offset vs keyset pagination: how does each work, and when would you pick which?
7. Why must you order by a unique column before paging? Give a concrete failure.
8. What is the difference between `IQueryable<T>` and `IEnumerable<T>`? Show a bug caused by mixing them.
9. How do you store and return dates in an API? Why `DateTimeOffset` on input? What is `timestamptz`?
10. A unique index exists and you also check `AnyAsync` before insert. Why both? What can still go wrong?
11. Why `PUT` for assigning tags instead of `POST`? What does idempotent mean?
12. With `pageSize=20`, a page sometimes contains fewer than 20 tasks and some tasks show only part of their tags. What would you check first? (Hint: where is `LIMIT` relative to the JOIN?)
13. How would you make the title search fast on a table with millions of rows in Postgres?
14. Why does `GET /projects/{id}/tasks` return 404 for an unknown project instead of an empty list?

<details><summary>Short answers</summary>

1. INNER = only matches; LEFT = all left rows + NULLs. EF uses LEFT so tasks with zero tags still come back.
2. A join table with two FKs (`task_item_id`, `tag_id`) and a composite PK. `SELECT g.* FROM tags g JOIN task_item_tags tt ON tt.tag_id = g.id WHERE tt.task_item_id = @id;`
3. Projection for reads (fewer columns, no tracking). `Include` only when you'll modify related entities (tracked, full rows).
4. One query per item in a loop. Detect with SQL logs; fix with a JOIN/projection or a batched `IN/ANY` query. Lazy loading fires queries implicitly when a navigation is touched.
5. Sibling collection joins multiply rows. Use `AsSplitQuery` with 2+ collections; downsides: more round-trips, no consistent snapshot without a transaction.
6. Offset skips k rows (page numbers, small/medium data); keyset continues after the last seen key (infinite scroll, large tables, stable under inserts).
7. Ties in a non-unique sort column can come back in any order per query → the same row on two pages, others never shown.
8. `IQueryable` translates to SQL; `IEnumerable` runs in memory. `db.Items.AsEnumerable().Where(...).Take(20)` loads the whole table.
9. Store UTC (`timestamptz`), accept `DateTimeOffset`, return ISO 8601 with `Z`. `timestamptz` normalises to UTC and does not keep the offset.
10. `AnyAsync` gives a friendly 409; the index is the real guarantee. Two concurrent requests can both pass the check → the index throws `DbUpdateException` (23505) → should be mapped to 409.
11. The body is the complete desired state; sending it twice gives the same result (idempotent). `POST` implies creating something new each time.
12. Check the generated SQL: `LIMIT/OFFSET` must be in a subquery on tasks **before** the LEFT JOIN, otherwise the limit cuts tag rows.
13. `ILIKE` + a `pg_trgm` GIN index (or full-text search with `tsvector` for word search). A leading-`%` `LIKE` can't use a B-tree index.
14. An empty 200 hides client bugs (wrong id). The resource in the path doesn't exist → 404.
</details>

---

## Phase 5 — Authentication & authorization (Identity + custom JWT)

**Built:** register/login/refresh/logout/me; ASP.NET Core Identity for users, PBKDF2 password hashing and lockout;
our own JWT access tokens (HS256, 15 min) + DB-stored, hashed, rotating refresh tokens (7 days) with reuse detection;
`Admin`/`User` roles seeded by migration; `AdminOnly` policy on tag delete; secure-by-default fallback policy;
project ownership with owner query filters (other users' data → 404); expand → backfill → contract migrations.
**Verified:** 2026-12-21 — 82/82 automated checks, run twice (auth, JWT claims, tampered/forged tokens, lockout,
ownership isolation on every endpoint, rotation, reuse detection, logout, concurrent-refresh race); DB checked for
hashed-only refresh tokens, lockout state, backfilled owners, `NOT NULL` with no default.

### Revision notes

**1. AuthN vs AuthZ**
- Authentication = who are you → **401**. Authorization = may you do this → **403**.
- Pipeline order: `UseAuthentication()` (builds `HttpContext.User` from the JWT) → `UseAuthorization()`.
- Return **404, not 403**, for another user's resource (don't confirm it exists). 403 for shared resources whose
  existence isn't secret (tag delete by non-admin).

**2. JWT**
- `header.payload.signature`, base64url. **Signed, not encrypted** — never put secrets in claims.
- Stateless: validated by signature + `iss`/`aud`/`exp`, no DB hit. Weakness: **can't be revoked** before `exp`.
- Our claims: `sub` (user id), `email`, `jti`, `role`. `MapInboundClaims = false` keeps short names.
- Validation must pin: issuer, audience, signing key, lifetime, **allowed algorithms** (`ValidAlgorithms`).
- `ClockSkew` default is **5 minutes** — set it small (30 s) or a 15-min token lives 20.
- HS256 = one shared secret (fine when one service issues + validates). RS256 = private key signs, public key
  verifies (when other services validate). Key ≥ 256 bits, from secrets storage, validated at startup.
- `JsonWebTokenHandler` (modern) over `JwtSecurityTokenHandler` (legacy).

**3. Refresh tokens**
- Short access token + long refresh token stored **server-side** (revocable).
- Store only a **hash** (SHA-256 is fine: 512 random bits can't be brute-forced; passwords need slow hashes).
- **Rotation:** every refresh revokes the old token and issues a new one.
- **Reuse detection:** a revoked token presented again = stolen copy → revoke all the user's sessions.
- Atomic revoke (`UPDATE … WHERE revoked_at IS NULL`, check affected rows) so two concurrent refreshes can't both win.
- Logout revokes the refresh token; the access token still works until `exp` (accepted trade-off).

**4. Passwords & Identity**
- Hash (one-way, salted, slow): Identity uses PBKDF2-HMAC-SHA512, 100k iterations, versioned (`AQAA…` prefix = v3).
- NIST 800-63B: **length** (12+) over composition rules.
- `CheckPasswordSignInAsync(lockoutOnFailure: true)` enforces lockout; `UserManager.CheckPasswordAsync` doesn't.
- Same error for unknown email / wrong password / locked (no account enumeration).
- `AddIdentityCore` for APIs; `AddIdentity` also adds cookie auth as the default scheme.
- Identity tables are named explicitly → naming conventions don't apply → rename them yourself.

**5. Authorization styles**
- Roles (labels in the token) → named **policies** (rules in one place) → **fallback policy** (secure by default).
- **Resource-based** (ownership): we filter in the query (`OwnedProjects`); alternatives: load + `IAuthorizationService`
  with an `AuthorizationHandler<TRequirement, TResource>`, or EF global query filters (implicit, easy to bypass by accident).
- **IDOR / BOLA** = #1 OWASP API risk: checking "logged in" but not "owns this record".
- Never take the owner from the request body (over-posting); take it from the token.
- Role changes apply at next token issue (≤ 15 min). Instant effect needs security-stamp checks or short tokens.

**6. Expand → backfill → contract**
- Add nullable column → fill existing rows → enforce `NOT NULL`. On live systems: separate deployments.
- EF scaffolds `defaultValue: Guid.Empty` + `UPDATE … SET col = default` when making a column required → replace
  with a real backfill and **no default**.
- Guard with `RAISE EXCEPTION`: a migration runs in a transaction, so a failed guard changes nothing.

**7. Supply chain**
- NU1903 = known-vulnerable package, often **transitive**. Diagnose with `dotnet nuget why <project> <package>`.
- Fix with CPM **transitive pinning** to a patched version; never `NoWarn`. Remove the pin once upstream is patched.

**8. Config**
- Options pattern + `ValidateDataAnnotations().ValidateOnStart()` = fail fast on bad/missing config.
- Secrets: user-secrets locally, env vars / Key Vault in prod. `TimeProvider` for testable time.

### Interview questions

1. 401 vs 403? When would you return 404 instead of 403?
2. Walk through a request with a JWT: which middleware does what, in which order?
3. Is a JWT encrypted? What stops someone changing `role` to `Admin`?
4. How do you "log out" a JWT? Why short access tokens + refresh tokens?
5. Explain refresh-token rotation and reuse detection. What attack does it mitigate?
6. Why store refresh tokens hashed? Why is SHA-256 OK for them but not for passwords?
7. Two requests refresh with the same token at the same moment. What goes wrong naively, and how did we prevent it?
8. Why `AddIdentityCore` and not `AddIdentity` in a JWT API?
9. What is IDOR/BOLA? Show how our code prevents it.
10. Roles vs policies vs claims vs resource-based authorization — when do you use each?
11. What does `ClockSkew` do, and why change the default?
12. HS256 vs RS256 — when would you switch?
13. How do you add a required column to a large table with existing data and no downtime?
14. A build fails with NU1903 for a package you never referenced. What do you do?
15. How would you protect `/login` against credential stuffing? (Lockout is only half the answer.)

<details><summary>Short answers</summary>

1. 401 = not authenticated; 403 = authenticated but not allowed. 404 for someone else's private resource, so you
   don't confirm it exists.
2. `UseAuthentication` → JwtBearer validates signature/iss/aud/exp/alg, builds `HttpContext.User` → `UseAuthorization`
   evaluates the endpoint's policies (or the fallback policy) → controller; services read the user via `ICurrentUserService`.
3. No, it's signed (JWS). Changing the payload invalidates the signature; validation fails → 401.
4. You can't revoke the access token; you revoke the refresh token and keep access tokens short (15 min).
5. Each refresh issues a new token and revokes the old; presenting a revoked token means a copy exists → revoke the
   whole family. Mitigates stolen/leaked refresh tokens.
6. A DB leak must not hand out live sessions. Refresh tokens are 512 random bits (unguessable), so a fast hash is
   enough; passwords are low-entropy and need slow, salted hashing.
7. Both read "active", both issue new pairs. We revoke with `UPDATE … WHERE revoked_at IS NULL` and only continue
   if exactly one row changed — the database decides the winner.
8. `AddIdentity` registers cookie authentication and makes it the default scheme, which conflicts with JWT.
9. Accessing objects by id without checking ownership. Every query starts from `OwnedProjects`/`OwnedTasks`
   (`WHERE owner_id = @userId`), so other users' rows don't exist (404).
10. Roles for coarse groups; policies to name rules (can combine roles/claims/requirements); claims for attributes;
    resource-based when the decision depends on the specific record (ownership).
11. Tolerance for clock drift when checking `exp`/`nbf`. Default 5 min would extend a 15-min token to 20.
12. When services other than the issuer validate tokens: they get the public key only, the private key never leaves.
13. Expand (nullable) → deploy code writing it → backfill in batches → contract (`NOT NULL`).
14. `dotnet nuget why` to find the path, pin a patched version centrally (transitive pinning), document why and
    when to remove; never suppress.
15. Per-IP / per-client rate limiting (`AddRateLimiter`), breached-password checks, MFA, monitoring — plus lockout.
</details>

---

## F1 — Angular setup (workspace, standalone, templates, signals, DI, dev proxy)

**Built:** Angular 22 workspace `task-tracker-web` in `web/` (`ng new --directory . --skip-git --style scss --routing
--ssr=false --zoneless --ai-config none`), angular-eslint (flat config, `maxWarnings: 0`, project rules), Prettier
scripts, Angular Material 22 (M3 azure theme), typed environments, `proxy.conf.json` (`/api` → `https://localhost:7201`),
app shell (Material toolbar + `<router-outlet>`), lazy-loaded Home page, `**` redirect, 3 Vitest smoke tests.
**Verified:** 2026-12-21. `npm run build`, `npm run lint`, `npm test` (3/3), `format:check` all clean. Probes: `any`,
`==` and an untyped export fail lint; implicit `any` and `null`→`number` fail the build (TS 6 strict by default).
`ng serve` → page renders, `GET :4200/api/projects` reaches the API through the proxy, unknown URLs redirect to `/`.

### Revision notes

**1. Workspace and `angular.json`**
- `angular.json` = the CLI's build file (≈ `.csproj` + `launchSettings.json`). Each **architect target** (`build`,
  `serve`, `test`, `lint`) names a **builder** plus options and **configurations** (`production`, `development`).
- `ng build` defaults to `production` (optimised, hashed file names, budgets); `ng serve` defaults to `development`
  (source maps, no optimisation, `fileReplacements` swaps in `environment.development.ts`).
- Budgets fail the build when the bundle grows too much: a performance guard in CI.
- `main.ts` → `bootstrapApplication(App, appConfig)`; `app.config.ts` is the composition root (≈ `Program.cs`).

**2. Standalone components**
- A component = TS class + `@Component` metadata (selector, template, styles, **`imports`**). Each component imports
  exactly what its template uses (≈ C# `using` per file). NgModules are the legacy way: recognise, don't write.
- Angular 22 defaults: standalone, **zoneless** (no `zone.js`; change detection is triggered by signals, events and
  async pipes) and **`OnPush`** change detection.

**3. Templates and data binding**
- Interpolation `{{ value }}` (escaped text) · property binding `[disabled]="isBusy()"` · event binding
  `(click)="save()"` · two-way `[(value)]="name"` (property + event, "banana in a box").
- Template expressions are type-checked (`strictTemplates`) and run in the component's context; members used only
  by the template are `protected`.

**4. Built-in control flow**
- `@if (cond) { } @else { }`, `@for (item of items(); track item.id) { } @empty { }`, `@switch`, `@let`.
- `track` tells Angular which DOM node belongs to which item, so a re-fetched list only patches what changed.
  Track by a stable id, never `$index` for entities.

**5. Signals basics**
- `signal(v)` = a value container: read `count()`, write `.set()` / `.update()`. `computed(() => …)` derives
  read-only, cached, lazily recalculated values. Angular knows which template reads which signal, so it re-renders
  only those views (no `zone.js` guessing).
- `effect()` is for side effects leaving Angular (storage, logging), never for syncing state.
- Compared with React: like `useState` + `useMemo` but with automatic dependency tracking (no dependency arrays).

**6. DI with `inject()`**
- `private readonly api = inject(ProjectsApi);` in a field initialiser (an injection context). Same container idea as
  .NET DI; `@Injectable({ providedIn: 'root' })` ≈ `AddSingleton` for the app (tree-shakable).
- Providers can also be registered in `app.config.ts`, on a route, or on a component (a child injector scope).
- `inject()` beats constructor injection: works in functional guards/interceptors, plays well with inheritance and
  field initialisers, and keeps types inferred.

**7. Dev proxy**
- The browser only talks to `http://localhost:4200`. The dev server forwards `/api/*` to `https://localhost:7201`
  server-to-server, so there is **no cross-origin request** → no CORS needed. `secure: false` because Node doesn't
  trust the .NET dev certificate.
- Production equivalent: a reverse proxy (nginx, Azure Front Door/App Gateway, YARP) or the API serving the built
  files, so the same relative `/api` URL keeps working. The proxy is dev-only; it is not in the build output.

### Interview questions

1. **What is a standalone component and why did Angular move away from NgModules?**
   <details><summary>Answer</summary>A component that declares its own dependencies in `imports` instead of belonging to an NgModule. Less boilerplate, clearer dependencies per file, better tree-shaking and lazy-loading per component. Default since v19; NgModules still work for legacy code.</details>
2. **What does zoneless change detection mean, and how does Angular know when to re-render?**
   <details><summary>Answer</summary>No `zone.js` monkey-patching of every async API. Angular schedules change detection when a signal read by a template changes, on template event handlers, `markForCheck()`, or the async pipe. Smaller bundle, fewer unnecessary checks, clearer stack traces.</details>
3. **`OnPush` vs `Eager` (old `Default`) change detection?**
   <details><summary>Answer</summary>`Eager` checks the component on every change-detection cycle. `OnPush` only checks it when an input reference changes, an event fires inside it, a signal it reads changes, or it's marked for check. `OnPush` is the default in Angular 22.</details>
4. **`signal` vs `computed` vs `effect`?**
   <details><summary>Answer</summary>`signal`: writable state. `computed`: derived, read-only, memoised, recalculates lazily when its dependencies change. `effect`: runs side effects when signals it reads change; not for deriving state (that causes extra cycles and glitches).</details>
5. **Why is `track` required in `@for`?**
   <details><summary>Answer</summary>It identifies each item so Angular can reuse DOM nodes across re-renders (moves/updates instead of destroy/recreate), keeping focus, scroll and component state, and performance. Track by a unique id.</details>
6. **`inject()` vs constructor injection?**
   <details><summary>Answer</summary>Same container. `inject()` works anywhere in an injection context (field initialisers, functional guards/interceptors, factory functions), avoids long constructors and `super(...)` chains. It throws if called outside an injection context (e.g. in a `setTimeout`).</details>
7. **Why does the dev proxy remove the need for CORS?**
   <details><summary>Answer</summary>CORS is enforced by the browser for cross-origin requests. With the proxy the browser calls its own origin (`localhost:4200`); the dev server makes the call to the API server-to-server, where CORS doesn't apply.</details>
8. **What happens in production, where `ng serve` and its proxy don't exist?**
   <details><summary>Answer</summary>The built static files are served by a web server/CDN. Either put a reverse proxy in front that routes `/api` to the API (same origin, still no CORS), or host them on different origins and configure CORS on the API for exactly that origin.</details>
9. **What are `fileReplacements` and why must environments never hold secrets?**
   <details><summary>Answer</summary>A build-time swap of one file for another per configuration (e.g. dev vs prod environment). Everything in the frontend bundle is downloadable and readable by anyone, so no secrets, keys or tokens.</details>
10. **Lazy loading with `loadComponent` / `loadChildren`: what does it buy you?**
    <details><summary>Answer</summary>The route's code is split into a separate chunk and downloaded only when the route is first visited, keeping the initial bundle small (faster first load). Visible in `ng build` output as "Lazy chunk files".</details>
