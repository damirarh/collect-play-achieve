# Playwright in the development sandbox

## Intent and scope

Allow the agent in the project's Docker Sandbox to run the existing mocked and
full-stack Playwright suites using the project-matched Chromium version. Keep
the current test behavior, isolated full-stack data, private Docker daemon, and
network restrictions. Firefox, WebKit, and changes to application behavior are
out of scope.

## Approaches

- **Chosen: install the project-matched browser in the sandbox.** Include
  Chromium's Debian runtime dependencies in the sandbox image and permit the
  required Playwright download hosts. After frontend dependency installation,
  the agent installs Chromium using the project's Playwright CLI. This avoids
  maintaining a second Playwright version pin.
- **Bake a pinned browser into the image.** This avoids a runtime download but
  introduces another version to synchronize and requires rebuilding the image
  whenever the project's Playwright browser revision changes.

## Design

Add the native libraries needed by Playwright Chromium to the existing Debian
13 sandbox mixin, and allow only the download hosts actually needed for the
browser and its supporting artifacts. Browser binaries stay in the sandbox
user's cache, not the shared workspace. Document the browser installation and
both test commands in the sandbox agent context and user-facing instructions.
Ensure the full-stack suite continues to start and clean up its own Aspire
instance and data without relying on an existing app.

Validate the kit, then use a newly created sandbox to install the browser and
run both Playwright suites. Investigate any sandbox-specific blockers rather
than weakening network isolation or modifying the existing sandbox. Existing
sandboxes must be recreated to receive changes to the mixin.
