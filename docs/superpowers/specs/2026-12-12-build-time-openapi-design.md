# Build-time OpenAPI specification

## Intent and scope

Generate the API's OpenAPI JSON during a normal API build so it is available
without running the application and can later be used to generate a Nuxt HTTP
client. Client generation and changes to the Nuxt application are out of scope.

## Approaches

- **Chosen: ASP.NET Core build-time OpenAPI tooling.** Reuse the API's existing
  OpenAPI configuration and endpoint metadata as part of the build. Ensure
  document generation does not perform database migrations.
- **Alternative: separate export command.** Run a specially configured host and
  save its document. This gives explicit control but requires a separate command
  or custom build integration.

## Design

- Generate an ignored JSON artifact at a predictable location under the API
  project's `obj` directory, with a stable path documented for future tooling.
- Include the same application operations and schemas as the existing development
  OpenAPI document, including its schema transformer.
- Avoid creating or modifying the application database during generation.
  Preserve migrations on normal application startup.
- Preserve the existing development-only OpenAPI endpoint and the production
  restriction. Do not change runtime authentication or gateway behavior.
- Validate the generated document and confirm normal startup behavior remains
  intact. Document the build command and artifact path.

The future generated client will need to target the gateway's `/api` prefix;
configuring that client is outside this change.
