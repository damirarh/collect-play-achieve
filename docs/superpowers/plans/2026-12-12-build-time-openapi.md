# Build-time OpenAPI Implementation Plan

> **For agentic workers:** Use the executing-plans or subagent-driven-development
> skill to implement this plan. Steps use checkbox syntax.

**Goal:** Generate an ignored OpenAPI JSON file with every API project build.

**Architecture:** ASP.NET Core's build-time generator loads the API entry point
and reuses its OpenAPI services. Skip database migrations only when the framework
document generator is the entry assembly; leave normal startup unchanged.

**Tech stack:** .NET 11, ASP.NET Core OpenAPI, MSBuild, TUnit.

**Spec:** `docs/superpowers/specs/2026-12-12-build-time-openapi-design.md`.

## Global constraints

- Write `api/CollectPlayAchieve.Api/obj/openapi/v1.json`; do not commit it.
- Do not configure or generate the Nuxt HTTP client.
- Do not change runtime authentication, gateway behavior, or production OpenAPI
  exposure.
- Keep the generated document consistent with the development document.
- Preserve centralized package versions and NuGet lock files.

## Review focus

- Build-time generation must not create or alter the configured database.
- Normal startup must still create and migrate its isolated test database.
- The generated document must include the same paths and schemas as the runtime
  document, including the ProblemDetails transformer.
- Release and incremental builds must continue to produce the artifact.
- Builds with redirected standard artifacts must still write to the documented
  project-local path.

---

### Task 1: Generate and validate the document

**Files:**
- Modify: `api/Directory.Packages.props`
- Modify: `api/CollectPlayAchieve.Api/CollectPlayAchieve.Api.csproj`
- Modify: `api/CollectPlayAchieve.Api/Program.cs`
- Modify: `api/CollectPlayAchieve.Api/packages.lock.json`
- Modify if restore changes it: `api/CollectPlayAchieve.Api.Tests/packages.lock.json`
- Modify: `api/CollectPlayAchieve.Api.Tests/CollectPlayAchieve.Api.Tests.csproj`
- Modify: `api/CollectPlayAchieve.Api.Tests/OpenApiTests.cs`
- Modify: `README.md`

**Interfaces:**
- Consumes: `AddOpenApi` and `ProblemDetailsSchemaTransformer`; the existing
  `ApiTestBase` and development OpenAPI endpoint.
- Produces: `api/CollectPlayAchieve.Api/obj/openapi/v1.json`, generated at build.

- [ ] **Step 1: Add a failing test.** Arrange for the test project to copy the
  generated JSON from the API project's documented path into the test output.
  Add `BuildDocument_MatchesDevelopmentDocument` to `OpenApiTests`: load that
  file, request `/openapi/v1.json` from a Development test host, parse both as
  JSON, and assert their `paths` and `components` subtrees are structurally
  equal. The existing documentation and production tests remain in place.

- [ ] **Step 2: Run the focused test and confirm it fails because the generated
  file is absent.** From `api/`, run
  `dotnet test CollectPlayAchieve.Api.Tests/CollectPlayAchieve.Api.Tests.csproj --treenode-filter '/*/*/OpenApiTests/*'`.

- [ ] **Step 3: Implement build-time generation.** Add
  `Microsoft.Extensions.ApiDescription.Server` at version `11.0.0` to
  centralized packages and reference it as a private build dependency in the API
  project. Set `OpenApiDocumentsDirectory` to the project-local `obj/openapi`
  directory and `OpenApiGenerateDocumentsOptions` to `--file-name v1`. Define
  `const string openApiDocumentGeneratorAssemblyName = "GetDocument.Insider";`
  and compare it with `Assembly.GetEntryAssembly()?.GetName().Name` to guard
  only the migration call, following the official ASP.NET Core documented
  generator detection. Restore lock files with normal .NET tooling.

- [ ] **Step 4: Verify the focused tests and database isolation.** Re-run the
  focused test command. In an isolated temporary directory, set
  `App__DataFolder` to a nonexistent child and run
  `dotnet build api/CollectPlayAchieve.Api/CollectPlayAchieve.Api.csproj`;
  confirm success, valid generated JSON, and that the child does not exist.
  Confirm the existing isolated-host tests still show normal database migration.

- [ ] **Step 5: Verify build variants.** Build the API in Release, build it a
  second time without source changes, and build with `UseArtifactsOutput=true`
  and a temporary `ArtifactsPath`; confirm each succeeds and the documented
  project-local JSON exists and contains the application paths.

- [ ] **Step 6: Document use.** Add a brief README section with
  `dotnet build api/CollectPlayAchieve.Api/CollectPlayAchieve.Api.csproj`, the
  generated file path, its ignored/disposable nature, the default .NET 11
  OpenAPI version, and the future client's need to use the gateway `/api` prefix.

- [ ] **Step 7: Verify the completed change.** Run the API tests from `api/`,
  `dotnet build api/CollectPlayAchieve.slnx`, and `dotnet csharpier check ./api`.
  Check that the generated JSON is ignored and not staged.

**References:** Official ASP.NET Core OpenAPI documentation:
https://raw.githubusercontent.com/dotnet/AspNetCore.Docs/main/aspnetcore/fundamentals/openapi/aspnetcore-openapi.md
TUnit basic-test documentation:
https://tunit.dev/docs/getting-started/writing-your-first-test.md
(the documentation site returned HTTP 403 while planning; verify access before
relying on APIs beyond existing project examples).

**Environment note:** The installed Git pre-commit hook requires .NET 10, which
is not currently installed; the approved design is staged but its commit failed.
