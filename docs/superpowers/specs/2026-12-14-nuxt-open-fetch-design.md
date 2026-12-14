# Nuxt OpenAPI client

## Intent and scope

Provide a typed HTTP client for future Nuxt features using the API's
build-generated OpenAPI document. Calls are intended for the browser only for
now; no authentication screens or other frontend features are included.

## Approaches

- **Chosen: browser-only client with the existing YARP gateway.** This is the
  smallest change and suits an authenticated application without search-engine
  or link-preview requirements. Add server-side support later if needed.
- **Replace YARP with a Nuxt proxy.** A common `/api` path could serve both
  browser and server calls, but this changes deployment, HTTPS termination, and
  proxy security. Consider it separately when designing the self-hosted image.
- **Support server calls with YARP now.** This would allow API-backed initial
  rendering but requires trusted server-side routing and request-scoped cookie
  handling without a current need for those capabilities.
- **Generate OpenAPI 3.1 rather than 3.2.** This matches the client module's
  documented support. Keeping 3.2 would rely on undocumented compatibility;
  maintaining separate versions would add complexity and risk divergence.

## Design

- Configure `nuxt-open-fetch` with the API's existing
  `api/CollectPlayAchieve.Api/obj/openapi/v1.json` build artifact and the
  gateway's `/api` base path. Keep generated types out of Git.
- Configure both build-time and Development OpenAPI documents to use OpenAPI
  3.1, preserving their existing equivalence and endpoint metadata. Update the
  OpenAPI documentation and assert the version in the existing API tests.
- Build the API before installing or preparing the web app on a fresh checkout;
  document that requirement and how to regenerate types after API changes.
- Document browser-only usage, including disabling server execution for Nuxt
  data-fetching composables. Do not claim that the module prevents all
  server-side use.
- Preserve the existing gateway, authentication, cookies, and runtime OpenAPI
  exposure. Do not implement Docker packaging or modify the starter UI.
- Verify client generation and OpenAPI linting against the actual generated 3.1
  document.
- Check that generated types represent actual API operations and that browser
  requests use the gateway path, including relevant authentication behavior.
