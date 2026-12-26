# User authentication

## Rules

- Uses ASP.NET Identity without default `MapIdentity` endpoints.
- No e-mail confirmation or password reset flows; users are created and managed by the API.
- Only the first user registers through a register endpoint, which is disabled after the first user is created. The first user is automatically assigned the `Administrator` role.
- If the administrator(s) can't log in, the password can be reset via command line on the host machine.
- The login endpoint uses the cookie approach.

## Cookie and request security

`POST /auth/login` accepts a JSON object with `username` and `password`. On
success it returns 204 and sets a persistent, HttpOnly, SameSite=Lax Identity
application cookie. Identity's default expiry, sliding renewal, and failed-login
lockout apply. Unknown users, wrong passwords, and locked accounts receive the
same 401 response. Missing credentials return a 400 validation problem.

`POST /auth/logout` requires authentication, returns 204, and clears the browser
cookie. An unauthenticated request returns 401. Logout does not revoke a copied
cookie: it remains usable until the ticket expires or its security stamp is
invalidated.

The Aspire gateway exposes these endpoints under `/api`, e.g. `/api/auth/login`.
There is no separate CSRF protection. SameSite=Lax does not distinguish sibling
subdomains or ports and can send cookies on cross-site top-level safe-method
navigation. Do not use GET requests to change state.

The API processes forwarded headers only from ASP.NET Core's trusted loopback
proxies by default. Do not trust forwarding headers from arbitrary clients.
Restrict accepted hosts at the gateway and API. Production cookies are Secure
and require HTTPS.

Data-protection keys are stored in the application database; see
[database.md](database.md) for storage and backup guidance.

## Endpoints

- `GET /init/status` - returns the registration status of the first user.
- `POST /init/register` - registers the first user with a username and password.
- `POST /auth/login` - logs in a user with a username and password.
- `POST /auth/logout` - logs out the current user.
- `PUT /auth/password` - changes the current logged-in user's password.
- `GET /auth/me` - requires authentication; returns `username` and
  `isAdmin`. Returns 401 if the current user no longer exists.
- `PUT /auth/me` - updates the current logged-in user's information.
- `GET /auth/users` - returns a list of all users (requires `Administrator` role).
- `POST /auth/users` - creates a new user (requires `Administrator` role).
- `GET /auth/users/{id}` - returns a specific user's information (requires `Administrator` role).
- `PUT /auth/users/{id}` - updates a specific user's information (requires `Administrator` role).
- `DELETE /auth/users/{id}` - deletes a specific user (requires `Administrator` role).

## CLI commands

- `CollectPlayAchieve.Api user list` - lists all users.
- `CollectPlayAchieve.Api user reset-password -u <username> -p <new-password>` - resets the password for a specific user.
