# web/CLAUDE.md — task-tracker-web (Angular)

Frontend rules for `web/`. The root `CLAUDE.md` still applies in full: **§1–§2 (who Het is, workflow, teaching
style, exercises, weak list, git rules) apply here unchanged** and are not repeated, so they can't drift apart.
This file only adds what is specific to the Angular app. If the two ever disagree, ask Het.

---

## 1. Teaching additions for the frontend

- Same lesson format and rules as root §2. In addition, **map every Angular concept to what Het already knows**:
  the .NET backend in this repo (DI, DTOs, middleware ↔ interceptors, policies ↔ guards) and React/Next.js
  (components, hooks ↔ signals, context ↔ services).
- Teach the **current** Angular way first (signals, standalone, `inject()`, built-in control flow), then briefly name
  the legacy way (NgModules, `*ngIf`, constructor injection, `@Input()`) so Het recognises it in older codebases and
  interviews. Never write the legacy way.
- Exercises with answers in `<details>` at the end of each step; notes + interview questions appended to
  `docs/learning-log.md` (one section per F-step).

---

## 2. Stack and versions

| Item | Choice |
|---|---|
| Framework | **Angular 22** (scaffolded with 22.3: core 22.3.4, CLI 22.3.2), TypeScript 6, `@angular/build` (esbuild/Vite) builder |
| Node / npm | Node `^22.22.3 \|\| ^24.15.0 \|\| >=26` (Angular 22 requirement); Het has Node 24 + npm 11 |
| UI | **Angular Material 22** (Material 3 theme via the `mat.theme()` Sass API), SCSS |
| State | **Signals** (`signal`, `computed`, `linkedSignal`, `effect` sparingly). **No NgRx** |
| Rendering | Client-side only (**no SSR**). **Zoneless** (no `zone.js`; the default, needs no provider) and **`OnPush` is the default change detection in Angular 22** (see §6) |
| Lint / format | **angular-eslint** 22 + typescript-eslint (flat config `eslint.config.js`, `maxWarnings: 0`) + **Prettier** 3 (`.prettierrc`: single quotes, width 100). Prettier formats; ESLint checks code quality, never formatting |
| Tests | **Vitest** 5 + jsdom via `@angular/build:unit-test` (`ng test`; Karma is deprecated). **1–2 focused tests per F-step** (see §15), not deferred to the review |
| Package manager | **npm** with the committed `package-lock.json`. **Ask Het before adding any npm package**, explain why (same rule as NuGet) |

---

## 3. Folder structure

```
web/
├── CLAUDE.md
├── angular.json                 # workspace + build/serve/lint config
├── proxy.conf.json              # dev server: /api → https://localhost:7201
├── eslint.config.js, .prettierrc
├── package.json, package-lock.json, tsconfig*.json
└── src/
    ├── main.ts                  # bootstrapApplication(App, appConfig)
    ├── index.html, styles.scss  # global styles + Material theme
    ├── environments/            # environment-config.ts (shape), environment.ts (prod), environment.development.ts
    └── app/
        ├── app.ts / .html / .scss   # root component = app shell (toolbar + <router-outlet>)
        ├── app.config.ts            # providers: router, HttpClient + interceptors, zoneless, Material
        ├── app.routes.ts            # top-level routes; features are lazy-loaded
        ├── core/                    # app-wide singletons, used once: interceptors, guards, auth/session
        │   │                        # state, error handling, layout pieces of the shell
        ├── shared/                  # reusable, dumb UI: components, pipes, directives, ProblemDetails model
        └── features/
            ├── home/                # temporary landing page (F1), replaced once projects exist
            ├── projects/            # one folder per feature
            │   ├── projects.routes.ts       # lazy-loaded child routes
            │   ├── data/                    # models (DTO mirrors) + API service for this feature
            │   └── <component folders>      # e.g. project-list/, project-detail/, project-form/
            ├── tasks/
            ├── tags/
            └── auth/
```
- **core/** = provided once, app-wide (like the backend's Infrastructure/composition root). **shared/** = no
  dependencies on features, no business state. **features/** may use core/ and shared/.
- **Between features:** a feature **may import another feature's `data/` folder** (its models and API service,
  e.g. `tasks` uses `ProjectResponse` or `TagsApi`), but **never its components or routes**. UI that two features
  need moves to `shared/`; navigation between features goes through the router (URLs), not imports.
- Feature folders, not type folders (no global `components/`, `services/`, `models/`). Same rule as the backend.

---

## 4. Naming and files (current Angular style guide)

- File names are **kebab-case and match the main identifier**, **without** type suffixes:
  `ProjectList` → `project-list.ts` + `project-list.html` + `project-list.scss` + `project-list.spec.ts`.
  No `.component.ts` / `.service.ts` (that's the pre-v20 style; recognise it, don't write it).
- Name classes by **responsibility**, not by type: `ProjectList`, `ProjectDetail`, `ProjectsApi` (HTTP),
  `AuthSession` (state). Functional guards/interceptors: `authGuard` in `auth-guard.ts`,
  `authInterceptor` in `auth-interceptor.ts`.
- Component selectors use the app prefix: `app-project-list`.
- One component per file; template and styles in separate files once they exceed a few lines.

---

## 5. TypeScript

- Strict everywhere. **TypeScript 6 turns `strict` on by default** and Angular 22 turns `strictTemplates` on by default, so
  `tsconfig.json` doesn't list them (verified with a probe: implicit `any` and `null`→`number` both fail the build).
  Never add `strict: false` / `strictTemplates: false`.
- **No `any`** (ESLint error). Use `unknown` and narrow it.
- **Type inference for locals** (`const total = items.length;`). **Explicit types on public APIs**: exported
  functions, public/protected methods' return types, `input<T>()`/`output<T>()`, service methods, models.
  (Note the contrast with the backend's "never `var`" rule: TS inference is idiomatic and fully static.)
- `readonly` wherever possible. Members used only by the template are `protected`; internals `private`.
  **No `_` prefix** (the backend's `_camelCase` is a C# convention, not a TS/Angular one).
- `const` by default, `let` only when reassigned, never `var`. `===` only.

---

## 6. Components

- **Standalone components only** (the default; never NgModules). Import exactly what the template uses.
- **`OnPush` is the default in Angular 22**, so don't write `changeDetection` at all. Never use
  `ChangeDetectionStrategy.Eager` (the renamed old `Default`, checked on every cycle).
- **Dependency injection with `inject()`** in field initialisers, never constructor injection:
  `private readonly projectsApi = inject(ProjectsApi);`
- **Signal-based APIs:** `input()` / `input.required()`, `output()`, `model()` for two-way binding,
  `viewChild()` / `contentChild()` queries. No `@Input()` / `@Output()` / `@ViewChild()` decorators.
- **Built-in control flow:** `@if` / `@else`, `@for` with a **`track` by id** (never by index for entity lists)
  plus `@empty`, `@switch`, `@let` for template locals, `@defer` where lazy UI helps. No `*ngIf` / `*ngFor`.
- Keep components thin: no HTTP calls in templates, no business logic in components beyond view state.
  Smart (routed page) components talk to services; presentational components only take inputs and emit outputs.
- Bind route params as inputs (`withComponentInputBinding()`), e.g. `readonly id = input.required<string>();`.
- `host` metadata instead of `@HostBinding` / `@HostListener`. `NgOptimizedImage` for images.

---

## 7. State: signals

- Component state = `signal()`; derived state = `computed()` (never copy state into a second signal by hand).
  `linkedSignal()` for state that resets when its source changes.
- `effect()` only for **side effects** that leave Angular (localStorage, logging, imperative third-party APIs),
  never to derive or sync state.
- App-wide state lives in `@Injectable({ providedIn: 'root' })` services exposing **readonly signals**
  (`asReadonly()`); only the service mutates them. No NgRx, no BehaviorSubject-based stores.
- RxJS only where streams genuinely fit (HTTP, debounced search input, cancellation). Bridge with `toSignal()` /
  `toObservable()`. Avoid manual `subscribe()`; if unavoidable, `takeUntilDestroyed()`.
- How reads are loaded (`httpResource()` / `resource()` vs `HttpClient` + `toSignal()`) is decided and taught in F2.

---

## 8. HTTP, models, errors

- **Models mirror the C# DTOs by hand** and keep the **same names** for traceability (`ProjectResponse`,
  `CreateProjectRequest`, `PagedResponse<T>`), in the feature's `data/` folder (cross-feature ones in `shared/`).
  - C# `Guid` → `string`; C# nullable (`string?`, `DateTime?`) → `T | null` (the API sends explicit `null`, so not `?:`).
  - **Dates in models are `string`** (ISO 8601 as sent over JSON). The API always returns **UTC** (`…Z`, e.g.
    `dueDateUtc: "2026-12-31T12:30:00Z"`).
  - **Date flow:** a Material datepicker gives a **local `Date`**. Send it as an **ISO 8601 string with the user's
    UTC offset** (e.g. `"2026-12-31T18:00:00+05:30"`) via one shared helper, so the backend's `DateTimeOffset` knows the
    exact instant (it converts to UTC). Don't send `toISOString()` of a date-only pick without thinking: local midnight
    becomes the previous day in UTC for users east of Greenwich. **Display** with `DatePipe` (`| date`), which renders
    in the browser's local time zone. Never parse or format dates by hand with string slicing.
  - C# enums (serialised as strings) → **string literal unions**: `type TaskItemStatus = 'Todo' | 'InProgress' | 'Done';`
    (not TS `enum`).
  - Responses are `interface`s with `readonly` properties.
  - A DTO change in `src/` updates the TS model in the same commit (root CLAUDE.md, Monorepo).
- One API service per feature (`ProjectsApi`) wraps `HttpClient`; components never call `HttpClient` directly.
  URLs are relative (`/api/projects`); the dev proxy and, in production, a reverse proxy make it same-origin.
- **Errors:** the API returns **ProblemDetails** (RFC 9457) for every 4xx/5xx. A shared `ProblemDetails` /
  `ValidationProblemDetails` model; 400 `errors` are mapped onto form fields; 401/403/404/409 get specific UX;
  500 shows a generic message (never the raw body). Success messages are created **here** (the API sends none).
- **Interceptors and guards are functional** (`HttpInterceptorFn`, `CanActivateFn`), registered with
  `provideHttpClient(withInterceptors([...]))` and in route definitions.

---

## 9. Routing

- `provideRouter(routes, withComponentInputBinding())`. Every feature is **lazy-loaded**:
  `{ path: 'projects', loadChildren: () => import('./features/projects/projects.routes') }` with a default export,
  and `loadComponent` for single pages.
- Routes mirror the API's resources (`/projects`, `/projects/:id`, `/tasks/:id`). Filters and paging live in the
  **URL query string** (shareable, back-button friendly).
- Guards protect routes (F5); the API remains the real security boundary (a guard is UX, not security).

---

## 10. Forms

- **Typed Reactive Forms** with `NonNullableFormBuilder` (`inject(NonNullableFormBuilder)`), no untyped
  `FormGroup` / `UntypedFormControl`, no template-driven forms.
- Client validators **mirror the DTO DataAnnotations** (e.g. `Name` required + `maxLength(100)`), so most errors are
  caught before the request; server 400s are still mapped back onto the controls (the server is authoritative).
- In F3, one form is also rebuilt with **Signal Forms** (`@angular/forms/signals`) to compare. Check its
  stability status in Angular 22 first and say so.

---

## 11. Styling and UI

- Angular Material components first; custom components only when Material has nothing suitable.
- One Material 3 theme in `styles.scss` (`mat.theme()`), using system CSS variables (`--mat-sys-*`) for custom
  styles instead of hard-coded colours. Component styles are scoped (default emulated encapsulation).
- Accessibility basics: semantic HTML, every form control has a label (`mat-label`), buttons vs links used correctly,
  keyboard reachable. Fix angular-eslint template a11y findings instead of disabling them.

---

## 12. Dev proxy, environments, commands

- **Dev proxy, no CORS:** `proxy.conf.json` forwards `/api` to `https://localhost:7201` (`secure: false`, because Node
  doesn't trust the .NET dev certificate from the macOS keychain). The browser only ever talks to `localhost:4200`.
- `environments/` holds non-secret config only (e.g. a production flag, app name). **Never secrets in the frontend**:
  everything in `web/` is shipped to the browser.
- Commands (run in `web/`):
  - `npm ci` after cloning (installs exactly the lockfile).
  - `npm start` → `ng serve` with the proxy → `http://localhost:4200` (start the API first).
  - `npm run build`, `npm run lint` and `npm test -- --watch=false` must pass with **0 errors and 0 warnings**
    before a step is done (same bar as `dotnet build`); `npm run format:check` must be clean (`npm run format` fixes).
  - Generate with the CLI (`ng generate component features/projects/project-list`), then adjust to these rules.
- `.gitignore` must cover `node_modules/`, `dist/`, `.angular/cache/`.

---

## 13. Git

- Root rules apply (Claude never commits or pushes; suggest the message). Scope frontend commits:
  `feat(web): …`, `chore(web): …`, `fix(web): …`.

---

## 14. Security (frontend)

- **Never `[innerHTML]` with untrusted content** (anything from the API or the user). Use interpolation (`{{ }}`)
  and property bindings, which Angular escapes/sanitises automatically.
- **Never `DomSanitizer.bypassSecurityTrust*`** (`Html`, `Script`, `Style`, `Url`, `ResourceUrl`). It switches off
  Angular's XSS protection for that value. If something seems to need it, stop and ask Het.
- No direct DOM manipulation (`document.*`, `ElementRef.nativeElement.innerHTML`); no `eval`/`new Function`.
- No secrets or keys in source or `environments/`. Where tokens are stored (memory, `localStorage`, `HttpOnly` cookie)
  is decided once, with Het, in the auth step and documented here; never store tokens ad hoc.
- The frontend is never the security boundary: guards, hidden buttons and disabled fields are UX. The API enforces.

---

## 15. Tests per F-step

Small, focused, and written in the same step as the code they cover; `npm test` must pass (0 failures) before a
step is done, like `npm run build` and `npm run lint`.

| Step | Test(s) |
|---|---|
| F1 | App shell renders the toolbar and a `<router-outlet>` (smoke test of the test setup itself) |
| F2 | The API service with `provideHttpClient()` + `provideHttpClientTesting()` / `HttpTestingController`: correct URL, method, mapping of the response, error path |
| F3 | A form component: client validation (required/max length), submit sends the right request body, server 400 `errors` show on the right fields |
| F4 | Task list filters/paging ↔ URL query params; tag assignment sends the full replacement list |
| F5 | The functional auth interceptor (adds the bearer header; refresh-on-401 retries once) and the auth guard (redirects when logged out) |

- Test behaviour through public APIs (inputs, outputs, rendered DOM, HTTP calls), not private members.
- Use Angular's test utilities (`TestBed`, `HttpTestingController`, component harnesses for Material) rather than
  mocking Angular itself.
