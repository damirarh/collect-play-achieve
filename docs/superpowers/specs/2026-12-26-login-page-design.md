# Login and current user

## Intent and scope

After initial setup, let users sign in and reach the main page, and let them
sign out from that page. Existing sessions must survive page reloads. The main
page needs only a logout button for now; user management, account editing, and
other main-page features are out of scope.

## Approaches

- **Chosen: implement `GET /auth/me`.** Return the current user's username
  and administrator status, and use the endpoint to check the persistent
  authentication cookie. This implements the already documented
  user-information endpoint and gives the frontend server-authoritative session
  state.
- **A dedicated session-check endpoint.** This would establish authentication
  but duplicate functionality of the planned user-information endpoint.
- **Browser-only login state.** This avoids a new endpoint, but can disagree
  with an expired or invalid cookie.

## API

- Add authenticated `GET /auth/me`, returning an object with a string
  `username` property and a boolean `isAdmin`. Resolve the current user and
  administrator status through the existing Identity infrastructure. An
  unauthenticated or no-longer-existing user receives a 401; unexpected errors
  follow existing problem-detail handling.
- Follow the existing query/handler, error, endpoint, and OpenAPI conventions.
  Update the generated frontend API contract using the repository's existing
  process.

## Application behavior

- On browser startup, check initialization first. While registration is
  available, preserve the existing setup flow. Otherwise check `/auth/me`
  before deciding where to navigate: a successful response means the user is
  signed in; 401 means signed out. A network or server error shows a retryable
  unavailable state instead of assuming the user is signed out.
- Centralize initialization, user state, and navigation decisions in reusable
  composables and middleware. Signed-out users go to `/login`; signed-in users
  visiting `/login` or `/init` go to `/`. Preserve direct-entry and reload
  behavior without redirect loops. Registration success transitions to login
  without another initialization check.
- Use the existing Nuxt UI form style for username, password, and a login
  button. Submit via the browser-only typed API client. Show field validation
  errors and a general error for invalid credentials or other failures, retain
  the entered values, and prevent duplicate submissions. After a successful
  login, establish current-user state and navigate to `/`.
- The main page has a logout button. On successful logout, clear the user state
  and navigate to `/login`. Treat a 401 as already signed out; on other
  failures remain on the main page and show a retryable error.
- Session state is checked again on reload; this design does not add live
  synchronization between browser tabs.

## Verification

Cover current-user response and unauthorized behavior, including administrator status;
login and logout success and failures; initialization precedence; direct
navigation and reload with and without a valid session; and retryable startup
errors. Preserve existing initialization and OpenAPI tests.
