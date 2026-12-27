# Basic Branding Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give Collect Play Achieve a consistent browser title, nested-letter logo, and branded login and administrator-registration screens.

**Architecture:** Set a default browser title and favicon independently of page rendering, then apply page-specific titles only while real pages are displayed. Share one accessible brand component between the two forms and keep its vector artwork consistent with the favicon; retain the existing status and authentication flows.

**Tech Stack:** Nuxt 4, Vue 3, TypeScript, SVG, Nuxt UI, Playwright.

**Spec:** `docs/superpowers/specs/2026-12-27-basic-branding-design.md`

## Global Constraints

- The application name is exactly `Collect Play Achieve`; named pages use `<page name> • Collect Play Achieve`.
- The existing home and registration page names are `Home` and `Register administrator`.
- The square logo has nested horizontal/vertical C, P, and A strokes: coral C, violet P, green A; refine the sketch during implementation and adapt shades for light and dark themes.
- Keep current forms, authentication behavior, and status-screen layout; do not introduce site-wide navigation.
- Use the existing web toolchain and tests; do not add dependencies.

## Review Focus

- JavaScript-disabled initial rendering: the tab already has the application name before API calls.
- Initialization or session failure: the error screen still has the application name and retry works.
- Client-side redirects, logout, and retry: the title changes to the destination without retaining a stale page title.
- Nuxt's own missing-route error: the tab remains branded even when the regular page tree cannot render.
- Light/dark and small-screen rendering: the logo remains visible, distinguishable, and does not cause horizontal overflow.

## File Structure

- Modify `web/nuxt.config.ts` for initial/default head metadata and favicon.
- Modify `web/app/app.vue` for status-aware title behavior if needed.
- Modify `web/app/pages/index.vue`, `login.vue`, and `init.vue` for their page titles and, on the two forms, the shared brand.
- Create `web/app/components/AppBrand.vue` for the logo and app name, plus `web/public/favicon.svg` for matching favicon artwork.
- Create or adjust `web/app/error.vue` only if Nuxt's own error screen overrides the branded default title; preserve a useful error message and recovery.
- Extend `web/tests/e2e/init.mocked.spec.ts`, `auth.mocked.spec.ts`, and `layout.mocked.spec.ts` for titles, transitions, theme, layout, and favicon.

### Task 1: Reliable browser titles

**Files:** Modify `web/nuxt.config.ts`, `web/app/app.vue`, `web/app/pages/index.vue`, `web/app/pages/login.vue`, `web/app/pages/init.vue`; conditionally create `web/app/error.vue`. Test `web/tests/e2e/init.mocked.spec.ts` and `web/tests/e2e/auth.mocked.spec.ts`.

**Interfaces:** Each real page declares its own title using Nuxt head metadata; the default/error title is `Collect Play Achieve`. The shared title template appends ` • Collect Play Achieve` exactly once.

- [ ] **Step 1: Write failing browser-title tests.** Extend the existing JavaScript-disabled loading test with `await expect(page).toHaveTitle("Collect Play Achieve")`. In the failed-status-and-retry test assert the error title is `Collect Play Achieve` and the successful registration title is `Register administrator • Collect Play Achieve`. In the login/logout test assert `Login • Collect Play Achieve`, then `Home • Collect Play Achieve`, then `Login • Collect Play Achieve` at the respective destinations. Add a signed-in request for a nonexistent path and assert its Nuxt error page title contains `Collect Play Achieve`.
- [ ] **Step 2: Run the tests and confirm they fail because the expected titles are absent.** Run `cd web && pnpm exec playwright test --project=mocked tests/e2e/init.mocked.spec.ts tests/e2e/auth.mocked.spec.ts --grep 'loading shell|failed status checks|login and logout|nonexistent'`.
- [ ] **Step 3: Implement the titles.** Configure an initial branded default and separator template; declare the page titles `Home`, `Login`, and `Register administrator`. Ensure that loading and error states cannot retain a previous page title. If Nuxt's own error page overrides the default, provide a branded error page while retaining a visible error and a recovery action.
- [ ] **Step 4: Re-run the command from step 2.** Expect all selected tests to pass, including the Nuxt error case.
- [ ] **Step 5: Commit the task's changed files** with message `feat: add branded browser titles`.

### Task 2: Shared logo and favicon

**Files:** Create `web/app/components/AppBrand.vue`, `web/public/favicon.svg`; modify `web/nuxt.config.ts`, `web/app/pages/login.vue`, `web/app/pages/init.vue`; test `web/tests/e2e/layout.mocked.spec.ts`.

**Interfaces:** `<AppBrand />` renders the square decorative logo immediately before visible `Collect Play Achieve` text. `/favicon.svg` serves matching square artwork; `link[rel="icon"]` points to it.

- [ ] **Step 1: Write failing branding tests.** Extend the existing registration/login viewport loop to assert one visible `Collect Play Achieve` brand above the respective heading, with the logo immediately preceding the text. In a separate test, emulate both `light` and `dark` color schemes and verify the brand and all three colored logo paths are visible. Assert the icon link resolves to a successful SVG response with a square viewBox and three letter paths. Keep the existing desktop, mobile, short-mobile, and no-horizontal-overflow checks.
- [ ] **Step 2: Run the tests and confirm they fail because branding is absent.** Run `cd web && pnpm exec playwright test --project=mocked tests/e2e/layout.mocked.spec.ts`.
- [ ] **Step 3: Implement the brand and favicon.** Build a square orthogonal nested-letter SVG using the selected coral/violet/green order and polish the agreed sketch. Use light/dark shades appropriate to their backgrounds; make the page icon decorative because adjacent text names the brand. Ensure the favicon retains the same shapes and colors. Place `<AppBrand />` above each existing card, centered with it without changing form behavior.
- [ ] **Step 4: Re-run the command from step 2.** Expect the branding and existing layout tests to pass. Visually inspect both themes and the favicon at small size; refine the sketch as needed.
- [ ] **Step 5: Run frontend checks.** From `web/`, run `pnpm lint`, `pnpm format:check`, `pnpm test`, and `pnpm test:e2e`. Expect all to pass; resolve regressions caused by this change.
- [ ] **Step 6: Commit the task's changed files** with message `feat: add app logo and branded forms`.
