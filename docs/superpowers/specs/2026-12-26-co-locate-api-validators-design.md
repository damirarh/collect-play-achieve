# Co-locate API validators with handlers

## Intent

Keep each API request's handler and FluentValidation rules together for easier navigation without changing validation behavior.

## Scope and constraints

- Move `LoginCommandValidator` into `LoginCommandHandler.cs` and `RegisterFirstUserCommandValidator` into `RegisterFirstUserCommandHandler.cs` as top-level sibling types.
- Preserve validator names, rules, visibility, and assembly-scan discovery; remove the now-redundant validator source files.
- Update `AGENTS.md` to describe the co-location convention instead of requiring separate `*CommandValidator.cs` files.
- Do not change validation behavior, registration, endpoints, or error mapping.

## Approaches

- **Top-level sibling types in handler files (chosen):** keeps the existing validator types independent while co-locating related source. This matches the request and preserves the current assembly-scan model.
- **Nested validator types:** co-locates them more tightly but changes their type structure without a need for that coupling.
- **Keep separate validator files:** preserves the current layout but does not meet the requested co-location.

## Verification

Run the API build and focused authentication API tests, then check CSharpier formatting.
