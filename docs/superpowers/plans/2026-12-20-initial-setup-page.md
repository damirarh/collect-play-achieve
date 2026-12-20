# Initial Setup Page Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Guide the first user through administrator registration and direct initialized installations to a placeholder login page.

**Architecture:** Fetch initialization status once in the browser at app startup, keep it in Nuxt state, and use it to guide initial and subsequent navigation. The form calls the existing typed API client and updates that state on registration success.

**Tech Stack:** Nuxt 4, Vue, Nuxt UI, Tailwind CSS, nuxt-open-fetch, Vitest, Nuxt test utilities, Playwright, Aspire, pnpm.

**Spec:** `docs/superpowers/specs/2026-12-20-initial-setup-page-design.md`

## Global Constraints

- Use the existing browser-only typed client and `/api` gateway; preserve API behavior.
- Use Nuxt UI without additional styling; login is a placeholder.
- Check status again only on app restart or when retrying a failed check.
- Add automated frontend tests using Vitest and Nuxt test utilities.
- Add Playwright browser tests with mocked API responses and a separate isolated full-stack smoke test.
- Follow [Nuxt 4 testing documentation](https://nuxt.com/docs/4.x/getting-started/testing) unless a project-specific need makes a deviation preferable; document any deviation and its reason.

## Review Focus

- Status request fails: show an error and retry, not a guessed redirect.
- Direct entry to either page: honor the cached startup status.
- Password mismatch: explain it without submitting to the API.
- API validation and conflict failures: show field or general messages and remain on the form.
- Successful registration: update cached state before navigating, with no second status request.

---

### Task 1: Setup flow and registration form

**Files:**
- Modify: `web/package.json`, `web/pnpm-lock.yaml`, `web/nuxt.config.ts`, `web/app/app.vue`
- Create: `web/app/assets/css/main.css`, `web/app/pages/init.vue`, `web/app/pages/login.vue`
- Create: `web/vitest.config.ts` and focused runtime tests under `web/tests/nuxt/`
- Create: Playwright configuration and browser tests under `web/tests/e2e/`
- Create as needed: a feature-local composable and route middleware under `web/app/` for shared startup state and routing.

**Interfaces:**
- Consumes: `$api("/init/status")` returning `registrationAvailable`, and `$api("/init/register", { method: "POST", body: { username, password } })`.
- Produces: `/init`, `/login`, and browser-session state representing loading, unavailable status, or registration availability.

- [ ] **Step 1: Configure automated tests.** Add Vitest, `@nuxt/test-utils`, `@vue/test-utils`, `happy-dom`, and `@playwright/test` as development dependencies with pnpm. Follow the Nuxt documentation's `defineConfig` and `defineVitestProject` setup for `tests/nuxt/`, and add a non-watch `test` script. Use Nuxt's documented `@nuxt/test-utils/playwright` fixtures and configuration for Playwright. Keep the Nuxt runtime and browser test files separate, and reset shared Nuxt state and mocks between tests. Configure separate Playwright projects or scripts for mocked and full-stack tests. Mocked tests run against a local Nuxt server and intercept `/api` requests; full-stack tests use Nuxt test utilities' target-host option with an explicitly provided isolated gateway URL and never start or modify an existing app or database. Install a Playwright browser only if it is missing.
- [ ] **Step 2: Write failing tests.** Add focused Nuxt tests asserting:
  - startup status `true` routes to `/init` and `false` routes to `/login`, including direct entry at either page; subsequent navigation does not fetch status again;
  - status failure displays an error, and retry fetches again and routes on success;
  - mismatched passwords produce a visible error and no registration request;
  - `400` username/password errors appear on the corresponding fields, while `409` and network/server failures appear as general errors; all retain the form;
  - success submits only username and password, routes to `/login`, and does not request status again;
  - repeated submit while a request is pending does not send duplicate requests.
- [ ] **Step 3: Confirm the tests fail.** Run `pnpm --dir web test` and verify the new behavior tests fail against the existing welcome screen rather than failing because the test environment is broken.
- [ ] **Step 4: Configure Nuxt UI.** Run `pnpm --dir web add @nuxt/ui tailwindcss`; register `@nuxt/ui` alongside existing modules, import `tailwindcss` and `@nuxt/ui` in `app/assets/css/main.css`, configure that stylesheet, and wrap the application with `UApp`. Keep the existing API client configuration.
- [ ] **Step 5: Implement startup state and navigation.** Fetch status only in the browser, gate page content until it resolves, and provide a visible error and retry on failure. Route according to cached status on initial entry and later navigation, avoiding redirect loops. SSR must not issue API calls. Keep state in memory so reload starts a fresh check.
- [ ] **Step 6: Implement the pages.** Use Nuxt UI form controls for username, password, password confirmation, and submit; label fields and use password input types. Block mismatches, submit only username and password, prevent duplicate submissions, map API field errors to their fields, and show other API or network errors visibly. On success update cached state before navigating to the login placeholder.
- [ ] **Step 7: Add browser tests.** Use `test`, `expect`, and hydration-aware `goto` from the documented `@nuxt/test-utils/playwright` fixtures. With mocked `/api` responses, assert direct entry routing, status retry, mismatched passwords, validation and conflict messages, successful registration, and status request counts. Add a separate full-stack smoke test that uses a supplied isolated Aspire gateway: start with an empty isolated database, register an administrator through the UI, verify the login redirect, then reload and verify that login remains the destination. Do not mock requests in this full-stack test.
- [ ] **Step 8: Verify automated and integrated behavior.** Run the Vitest suite and mocked Playwright suite. For the full-stack suite, create a dedicated temporary data directory, set `App__DataFolder` for a new isolated AppHost process, verify the API actually uses that directory before registration, and discover its gateway URL via Aspire. Use Aspire orchestration guidance to start, wait for, and stop only this test-owned AppHost; never stop another user's process. Run the full-stack test against that URL and remove only the test-owned data afterward. Confirm no status request occurs during SSR.
- [ ] **Step 9: Run project checks.** Run `pnpm --dir web exec nuxt typecheck`, `pnpm --dir web build`, `pnpm --dir web lint`, and `pnpm --dir web format:check`; resolve failures caused by this change. Check `git diff` for only intended changes.
