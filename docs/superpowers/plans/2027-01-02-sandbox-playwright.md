# Sandbox Playwright Implementation Plan

**Goal:** Enable both existing Playwright suites in a newly created project sandbox.

**Architecture:** Add Debian Chromium runtime packages to the existing kit and
allow the browser download redirects. The agent installs the browser matching
the project's installed Playwright version into its own cache.

**Tech stack:** Docker Sandbox v3 mixin, Debian 13, pnpm, Playwright, Aspire.

**Spec:** `docs/superpowers/specs/2027-01-02-sandbox-playwright-design.md`

## Global constraints

- Preserve existing app behavior, test isolation, private Docker daemon, and network restrictions.
- Do not add Firefox or WebKit, or pin a second Playwright version.
- Do not alter the existing sandbox; use a newly named one for verification.

## Review focus

- Chromium and supporting downloads redirect to different hosts: install successfully under sandbox network policy.
- Project Playwright updates select a new browser revision: install through the local project CLI.
- Browser binaries must not be shared with the host workspace: verify installation in the sandbox user's cache.
- Full-stack tests must isolate data and stop their AppHost: run the existing full-stack suite.
- The kit supports both amd64 and arm64: use architecture-neutral Debian packages and verify kit build on the available architecture.

### Task 1: Configure and verify Playwright in the sandbox

**Files:** Modify `sandbox/cpa/cpa.dockerfile`, `sandbox/cpa/cpa.yaml`,
`sandbox/cpa/context.md`, and `README.md`; change other files only if an actual
sandbox-specific blocker requires it.

- [x] Before editing, establish the missing-browser or dependency failure in a
  sandbox-compatible check without changing the existing sandbox.
- [x] Add Playwright's Debian 13 Chromium packages and needed fonts to the kit
  image. Add only required download hosts, including the verified redirects
  `cdn.playwright.dev`, `storage.googleapis.com`, and
  `playwright.download.prss.microsoft.com`.
- [x] Document `pnpm --dir web exec playwright install chromium` after the
  existing frozen frontend install, and document the mocked and full-stack test
  commands in the sandbox instructions and agent context.
- [x] Run `sbx kit validate ./sandbox/cpa`, create a uniquely named sandbox
  using `sbxenv.yaml`, reuse the installed frontend dependencies, install
  Chromium, and verify the browser cache is outside the mounted workspace.
- [x] Run `pnpm --dir web test:e2e` and `pnpm --dir web test:e2e:full` in that
  sandbox. Investigate failures and verify cleanup, keeping the original
  sandbox untouched. If sandbox creation is blocked, report the exact blocker.
- [x] Review the final diff and run relevant existing formatting checks.

Verification: the mocked suite passed all 43 tests. The full-stack suite's
normal run was blocked by the existing YamlDotNet 18.1.0 NuGet advisory; its
single test passed with `NuGetAudit=false` for that run only. The test AppHost
was stopped afterward.
