# Initial setup page

## Intent and scope

Guide the first user through creating the initial administrator, then show a
placeholder login page. Use Nuxt UI without additional styling. Login
functionality and changes to API behavior are out of scope.

## Approaches

- **Chosen: check once at browser startup.** Keep the result in memory and
  update it after registration succeeds. This avoids repeated requests because
  registration availability does not revert during an app session.
- **Check on every navigation.** This detects changes made by another browser
  sooner, but adds requests that are unnecessary for the normal setup flow.

## Design

- Use the existing browser-only typed client and `/api` gateway. On each app
  startup, fetch `/init/status` before showing either setup or login. Apply
  the cached result to direct page entries and subsequent navigation.
- Route to `/init` while registration is available and `/login` otherwise.
  Show a retryable error if the initial status request fails rather than
  assuming a status. Reloading the app checks status again.
- The setup form contains username, password, and password confirmation. Block
  submission and show an error when the passwords differ. Submit only username
  and password to `/init/register`.
- On success, mark registration unavailable in memory and navigate to the
  placeholder login page without another status request. Show API field and
  general errors on failure, including when another browser has already
  registered the first user.
- Install and configure Nuxt UI, preserving the existing gateway and API
  contract. Validate the flow, including direct entry, failed status checks,
  mismatched passwords, API errors, and successful registration.
