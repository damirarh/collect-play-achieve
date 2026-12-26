# Login and Current User Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Provide persistent-session-aware login and logout, backed by the current-user API.

**Architecture:** Add an authenticated Identity-backed `/auth/me` query, then use it in a shared browser-side authentication state alongside the existing initialization state. Route only after initialization and session checks resolve, with explicit retry and failure states.

**Tech Stack:** ASP.NET Core Identity, .NET, TUnit, Nuxt, Vue, Nuxt UI, Vitest, Playwright.

**Spec:** `docs/superpowers/specs/2026-12-26-login-page-design.md`

## Global Constraints

- `GET /auth/me` returns a `username` string and a boolean `isAdmin`.
- Use the existing `/api` gateway, generated `useApi` client, feature handlers, error mapping, and OpenAPI conventions.
- Initialization takes precedence; preserve the existing setup and registration flow.
- Do not add account editing, user management, other main-page features, or live cross-tab synchronization.
- Browser API requests must have server execution disabled.

## Review Focus

- A cookie for a deleted user must not produce an authenticated user: test the missing-user query and HTTP response in Task 1.
- A session check returning 500 or a network error must not be interpreted as signed out: test retry in Task 2.
- A successful login followed by a failed session check must not show the main page: test unavailable state and retry in Task 2.
- A pending login must not submit twice; malformed/non-JSON failures must remain visible: test both in Task 2.
- Logout returning 401 must reach login, while 500/network failures must retain the main page: test both in Task 2.

---

### Task 1: Current-user endpoint

**Files:**
- Create: `api/CollectPlayAchieve.Api/Features/Auth/CurrentUserQueryHandler.cs`
- Modify: `api/CollectPlayAchieve.Api/Features/Auth/AuthEndpoints.cs`
- Modify: `api/CollectPlayAchieve.Api.Tests/Features/Auth/AuthEndpointsTests.cs`
- Create: `api/CollectPlayAchieve.Api.Tests/Features/Auth/CurrentUserQueryHandlerTests.cs`
- Modify: `docs/authentication.md`

**Interfaces:**
- Consumes: `UserManager<IdentityUser>`, authenticated principal's `ClaimTypes.NameIdentifier`, `Error.Authentication.Required`.
- Produces: `CurrentUserQuery(string? UserId) : IQuery<CurrentUserResponse>`; `CurrentUserResponse(string Username, bool IsAdmin)`; `CurrentUserQueryHandler : IQueryHandler<CurrentUserQuery, CurrentUserResponse>`; authenticated `GET /auth/me` returning `200` with `{ "username": string, "isAdmin": boolean }`, or a problem response with `401` or `500`.

- [ ] **Step 1: Write failing endpoint and handler tests.** In `AuthEndpointsTests`, register and log in the initial administrator; assert `/auth/me` returns `"admin"` and `isAdmin: true`; assert an ordinary user receives `isAdmin: false` and requests before login and after logout return the existing authentication-required 401 problem. Delete the signed-in user and assert `/auth/me` returns 401. In `CurrentUserQueryHandlerTests`, assert a real user with multiple roles returns its username and administrator status, and a missing/null ID returns `Error.Authentication.Required`.
- [ ] **Step 2: Run the tests and confirm failure.** Run `cd api && dotnet test CollectPlayAchieve.Api.Tests/CollectPlayAchieve.Api.Tests.csproj --treenode-filter '/*/*/AuthEndpointsTests/*|/*/*/CurrentUserQueryHandlerTests/*'`; expect the new tests to fail because the endpoint and handler do not exist. If the runner rejects the combined tree filter, run each class separately with its own `--treenode-filter`.
- [ ] **Step 3: Implement the query and endpoint.** Resolve the user by ID and check the administrator role through `UserManager`; missing ID or user yields `Error.Authentication.Required`. Keep the endpoint a thin adapter using the principal and query handler. Require authorization and document the response schema, each property, and explicit 200/401/500 responses. Update the authentication endpoint documentation with its response.
- [ ] **Step 4: Verify API behavior and regenerate the schema.** Run `dotnet build api/CollectPlayAchieve.slnx`, then rerun the focused API tests and the `OpenApiTests` class using `--treenode-filter`; expect all to pass. The API build writes `api/CollectPlayAchieve.Api/obj/openapi/v1.json`, which Nuxt consumes.
- [ ] **Step 5: Commit the task.** Stage only its source, tests, and documentation; commit with `Add current user endpoint`.

### Task 2: Session routing, login, and logout

**Files:**
- Create: `web/app/composables/useAuthSession.ts`
- Modify: `web/app/composables/useInitStatus.ts`
- Modify: `web/app/middleware/setup.global.ts`
- Modify: `web/app/app.vue`
- Modify: `web/app/pages/init.vue`
- Modify: `web/app/pages/login.vue`
- Modify: `web/app/pages/index.vue`
- Modify: `web/tests/nuxt/init.test.ts`
- Create: `web/tests/nuxt/auth.test.ts`
- Modify: `web/tests/e2e/init.mocked.spec.ts`
- Create: `web/tests/e2e/auth.mocked.spec.ts`
- Modify: `web/tests/e2e/init.full.spec.ts`

**Interfaces:**
- Consumes: Task 1's `/auth/me`, existing `POST /auth/login`, `POST /auth/logout`, `GET /init/status`, and `POST /init/register`.
- Produces: `useAuthSession()` exposing shared `user`, `status`, `refresh()` and `clear()`; `status` distinguishes `unknown`, `loading`, `signed-in`, `signed-out`, and `error`. `refresh()` checks `/auth/me`, treats 401 as signed out and other failures as error; `clear()` clears the user and marks signed out.

- [ ] **Step 1: Write failing routing and startup tests.** Test initialization available routes to `/init` without an `/auth/me` request; initialization unavailable plus `/auth/me` 401 routes direct `/` or `/init` to `/login`; a valid session routes direct `/login` and `/init` to `/`; a reload restores the valid session; 500 and network errors show the unavailable screen and retry succeeds. Existing registration success still reaches `/login` without another initialization request. Update old mocked tests to supply a 401 for `/auth/me` when initialization is unavailable.
- [ ] **Step 2: Write failing form and logout tests.** Verify login submits `{ username: "admin", password: "Password123!" }`, checks `/auth/me`, and opens `/` on success; 400 renders each username/password error separately, 401 and non-JSON/network errors show a general error while retaining inputs, and a pending request cannot submit twice. Verify successful login followed by failed `/auth/me` shows retryable unavailable state, not `/`. Verify logout success or 401 clears state and routes to `/login`; 500/network failure keeps `/` visible with an error and retry.
- [ ] **Step 3: Run tests and confirm failure.** Run `cd web && pnpm test` and `pnpm test:e2e`; expect the added tests to fail against the placeholder and existing unconditional login routing.
- [ ] **Step 4: Implement session state and routing.** Use the generated response type and browser-only `useApi`. Check initialization before session on startup, maintain shared reactive state, and make middleware respect loading/error states without redirect loops. Keep registration success as an explicit transition to signed-out login. Recheck session after successful login; session-check failure uses the existing retryable unavailable screen.
- [ ] **Step 5: Implement login and logout pages.** Follow `init.vue`'s Nuxt UI, reactive form/error, `FormFieldErrors`, and problem-detail patterns. Prevent duplicate requests. On logout 401 clear local state just as for success; on other errors keep the user on the main page and display an error.
- [ ] **Step 6: Verify the browser and real gateway flows.** Run `cd web && pnpm test && pnpm test:e2e`. Extend the isolated full-stack registration test to log in, reload on `/`, log out, and reload on `/login`, then run `pnpm test:e2e:full` using the existing isolated runner. Expect all tests to pass; do not target an existing running app.
- [ ] **Step 7: Check formatting and lint.** Run `dotnet csharpier check ./api` at the repository root, and `pnpm lint && pnpm format:check` from `web/`; expect clean results.
- [ ] **Step 8: Commit the task.** Stage only its frontend source and test changes; commit with `Add login and logout flow`.
