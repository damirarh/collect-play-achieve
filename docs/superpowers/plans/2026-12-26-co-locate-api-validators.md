# Co-locate API Validators Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Keep API request validators in their corresponding handler source files without changing behavior.

**Architecture:** Move each validator as a top-level sibling type into its handler's existing file. Preserve its name, rules, visibility, and assembly-scan discovery; update repository guidance to match.

**Tech Stack:** .NET, C#, FluentValidation, Scrutor, TUnit.

**Spec:** `docs/superpowers/specs/2026-12-26-co-locate-api-validators-design.md`

## Global Constraints

- Preserve validator names, rules, visibility, and assembly-scan discovery; remove the now-redundant validator source files.
- Do not change validation behavior, registration, endpoints, or error mapping.

## Review Focus

- Validator discovery and existing auth validation responses remain unchanged; verify with the API build and focused `AuthEndpointsTests`.

---

### Task 1: Co-locate auth validators and update guidance

**Files:**
- Modify: `api/CollectPlayAchieve.Api/Features/Auth/LoginCommandHandler.cs`
- Modify: `api/CollectPlayAchieve.Api/Features/Auth/RegisterFirstUserCommandHandler.cs`
- Delete: `api/CollectPlayAchieve.Api/Features/Auth/LoginCommandValidator.cs`
- Delete: `api/CollectPlayAchieve.Api/Features/Auth/RegisterFirstUserCommandValidator.cs`
- Modify: `AGENTS.md`
- Test: `api/CollectPlayAchieve.Api.Tests/Features/Auth/AuthEndpointsTests.cs`

**Interfaces:**
- Consumes: Existing `LoginCommand` and `RegisterFirstUserCommand` validators, discovered as `IValidator<T>` by the assembly scan.
- Produces: The same top-level `LoginCommandValidator` and `RegisterFirstUserCommandValidator` types in their respective handler files, with no behavior or registration changes.

- [ ] **Step 1: Move the validator declarations.** Place each unchanged validator as a top-level sibling type in its matching handler file, retaining `using FluentValidation;`; remove the two standalone validator files.
- [ ] **Step 2: Update `AGENTS.md`.** Replace the requirement for separate `*CommandValidator.cs` files with the convention that a request's validator is a top-level type in its corresponding handler file.
- [ ] **Step 3: Verify API behavior and formatting.** Run `cd api && dotnet test CollectPlayAchieve.Api.Tests/CollectPlayAchieve.Api.Tests.csproj --treenode-filter '/*/*/AuthEndpointsTests/*'`, `dotnet build api/CollectPlayAchieve.slnx`, and `dotnet csharpier check ./api` from the repository root. Expect focused auth tests, build, and format check to pass.
