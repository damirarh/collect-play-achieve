# Nuxt Minimal Starter

Look at the [Nuxt documentation](https://nuxt.com/docs/getting-started/introduction) to learn more.

## Setup

Use the Node version in `.node-version` and install dependencies with pnpm:

```bash
pnpm install --frozen-lockfile
```

## Development Server

Start the development server on `http://localhost:3000`:

```bash
pnpm dev
```

## Production

Build the application for production:

```bash
pnpm build
```

Locally preview production build:

```bash
pnpm preview
```

Check out the [deployment documentation](https://nuxt.com/docs/getting-started/deployment) for more information.

## Formatting

Format files:

```bash
pnpm format
```

Check formatting without changing files:

```bash
pnpm format:check
```

## Linting

Run lint checks:

```bash
pnpm lint
```

Run lint with automatic fixes:

```bash
pnpm lint:fix
```

## Testing

Run Nuxt runtime tests and mocked browser tests:

```bash
pnpm test
pnpm exec playwright install chromium # first run, if Chromium is missing
pnpm test:e2e
```

Run the full-stack browser test with the Aspire CLI installed:

```bash
pnpm test:e2e:full
```

The runner starts an isolated AppHost with a temporary database, verifies its
gateway, runs the test, and stops the AppHost and removes the database. It
refuses to run if this AppHost is already running. If startup cannot identify
the AppHost or stopping fails, it preserves the temporary data and reports it.
