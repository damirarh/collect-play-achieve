# Clear Spectral OpenAPI Warnings Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Remove all current Spectral warnings from the generated OpenAPI document without weakening the standard ruleset.

**Architecture:** Configure document-level metadata through the existing ASP.NET Core OpenAPI registration, and assign route names to the four existing endpoints so OpenAPI emits stable operation IDs. Verify the runtime document and build-generated document remain aligned.

**Tech Stack:** .NET 11, ASP.NET Core OpenAPI, TUnit, Spectral CLI.

**Spec:** `docs/superpowers/specs/2026-12-12-clear-spectral-openapi-warnings-design.md`

## Global Constraints

- Set the OpenAPI server URL to `/api`, the gateway prefix that is removed before requests reach the API.
- Set the info description to `Authentication and initial administrator registration for Collect Play Achieve.`
- Use `https://github.com/damirarh/collect-play-achieve/issues` as the contact URL; no separate support contact is documented.
- Add operation names `Login`, `Logout`, `GetInitStatus`, and `RegisterFirstUser`.
- Keep the standard Spectral ruleset, endpoint behavior, and development-only runtime OpenAPI exposure unchanged.

## Review Focus

- The emitted server URL must be `/api`, not the upstream API service URL; assert it in the runtime OpenAPI test and generated document.
- `info.description` and `info.contact.url` must match the selected public metadata; assert their exact values.
- Each operation ID must be unique and attached to its intended route; assert all four path/method values.
- `AddDocumentTransformer` metadata must be present in both runtime and build-generated documents; compare the relevant fields.
- Standard Spectral rules must remain enabled and produce zero warnings; run `pnpm --dir web lint:openapi` after the API build.

---

### Task 1: Add OpenAPI metadata and stable operation IDs

**Files:**
- Modify: `api/CollectPlayAchieve.Api/Program.cs`
- Modify: `api/CollectPlayAchieve.Api/Features/Auth/AuthEndpoints.cs`
- Modify: `api/CollectPlayAchieve.Api/Features/Auth/InitEndpoints.cs`
- Modify: `api/CollectPlayAchieve.Api.Tests/OpenApiTests.cs`

**Interfaces:**
- Consumes: the existing `AddOpenApi` registration, `IEndpoint` route mappings, `ApiTestBase`, and standard Spectral ruleset.
- Produces: runtime and generated OpenAPI documents with server, info, and operation-ID metadata asserted by `DevelopmentDocument_IncludesSpectralRequiredMetadata`.

- [ ] **Step 1: Write the failing metadata test.** Add `DevelopmentDocument_IncludesSpectralRequiredMetadata` to `OpenApiTests`. Request `/openapi/v1.json` in the existing Development test host and assert `servers[0].url`, the exact info description and contact URL, and operation IDs `Login`, `Logout`, `GetInitStatus`, and `RegisterFirstUser` for their corresponding four routes. Extend `BuildDocument_MatchesDevelopmentDocument` to compare the `info` and `servers` subtrees as well as `paths` and `components`, so the build artifact proves the same metadata.
- [ ] **Step 2: Run the focused OpenAPI tests and confirm the new test fails** because the document lacks the server, info fields, and operation IDs.
- [ ] **Step 3: Add document metadata in `Program.cs`.** Extend the existing `AddOpenApi` options with a document transformer that sets server URL `/api`, the specified info description, and contact URL. Preserve the existing `ProblemDetailsSchemaTransformer`.
- [ ] **Step 4: Add route names.** Apply `.WithName(...)` to the four existing mappings in `AuthEndpoints` and `InitEndpoints`, using the exact names from the Global Constraints.
- [ ] **Step 5: Run focused OpenAPI tests.** From `api/`, run `dotnet test CollectPlayAchieve.Api.Tests/CollectPlayAchieve.Api.Tests.csproj --treenode-filter '/*/*/OpenApiTests/*'`; all tests must pass.
- [ ] **Step 6: Verify the generated document and lint.** Run `dotnet build api/CollectPlayAchieve.Api/CollectPlayAchieve.Api.csproj`, then `pnpm --dir web lint:openapi`; Spectral must report zero problems.
- [ ] **Step 7: Run the full API test suite.** From `api/`, run `dotnet test CollectPlayAchieve.Api.Tests/CollectPlayAchieve.Api.Tests.csproj`; all tests must pass.
- [ ] **Step 8: Commit the task.**

```bash
git add -- api/CollectPlayAchieve.Api/Program.cs api/CollectPlayAchieve.Api/Features/Auth/AuthEndpoints.cs api/CollectPlayAchieve.Api/Features/Auth/InitEndpoints.cs api/CollectPlayAchieve.Api.Tests/OpenApiTests.cs
git commit -m "fix Spectral OpenAPI warnings"
```
