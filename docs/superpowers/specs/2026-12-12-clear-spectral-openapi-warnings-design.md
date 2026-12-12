# Clear Spectral OpenAPI warnings

## Intent and scope

Remove the seven warnings from Spectral's standard OpenAPI rules without
weakening the ruleset. Add accurate metadata to the generated OpenAPI document;
do not change API routes, runtime behavior, or OpenAPI exposure.

## Approaches

- **Chosen: correct metadata at its source.** Configure document-level metadata
  with the existing ASP.NET Core OpenAPI registration, and name the existing
  endpoint routes so OpenAPI gets stable operation IDs.
- **Alternative: suppress the rules.** This would make lint output quieter
  without correcting the generated contract, so it does not meet the request.

## Design

- Set the OpenAPI server URL to `/api`, the gateway prefix that is removed
  before requests reach the API.
- Set the info description to `Authentication and initial administrator
  registration for Collect Play Achieve.` Use the repository's GitHub Issues
  URL as the contact URL; no separate support contact is documented.
- Add stable operation names `Login`, `Logout`, `GetInitStatus`, and
  `RegisterFirstUser` to the corresponding existing route mappings.
- Verify the build-generated document has those fields, remains consistent
  with runtime OpenAPI metadata, and passes Spectral with no warnings.
- Keep the standard Spectral ruleset, existing endpoint behavior, and
  development-only runtime OpenAPI exposure unchanged.
