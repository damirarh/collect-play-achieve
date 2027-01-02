# Collect Play Achieve

## OpenAPI specification

Build the API to generate its OpenAPI 3.1 specification:

```sh
dotnet build api/CollectPlayAchieve.Api/CollectPlayAchieve.Api.csproj
```

Lint the generated document with Spectral's standard OpenAPI rules:

```sh
pnpm --dir web lint:openapi
```

The generated file is `api/CollectPlayAchieve.Api/obj/openapi/v1.json`. It is
ignored by Git and used by `nuxt-open-fetch` to generate the Nuxt API client.
Build the API before installing or preparing the web app on a fresh checkout:

```sh
dotnet build api/CollectPlayAchieve.Api/CollectPlayAchieve.Api.csproj
pnpm --dir web install --frozen-lockfile
```

After changing the API, rebuild it and run `pnpm --dir web exec nuxt prepare`
to regenerate client types; restart the Nuxt development server if it is
running. The client calls the gateway through `/api`.

Use the client in the browser only. For data-fetching composables, explicitly
disable server-side execution:

```ts
const { data } = await useApi("/init/status", { server: false });
```

Call mutations from browser interactions, for example:

```ts
const { $api } = useNuxtApp();
async function login(username: string, password: string) {
  await $api("/auth/login", { method: "POST", body: { username, password } });
}
```

The raw `$api` client is also available on the server and does not itself
prevent server-side calls; server-side API usage is not configured.

## Docker Sandbox

The local [Docker Sandboxes](https://docs.docker.com/ai/sandboxes/) environment
adds .NET 11, Node v26.13.0, pnpm 10.34.9, Aspire CLI 17.0.0, and the
`sbx/git-identity` kit for Git identity support. The project toolchain uses a
**v3 mixin**, compatible with the `copilot` shortcut as resolved by `sbx`
v0.51.0. Some Docker documentation still describes that shortcut as v2; do not
combine this mixin with a v2 workload.

From the repository root on the host:

```sh
sbx env run ./sbxenv.yaml
```

Approve the environment and use Docker's normal Copilot credential setup.
The first creation builds the toolchain; subsequent runs attach to the same
sandbox. The root environment file is mounted read-only, and it contains no
host lifecycle commands or secrets.

Alternatively, without environment-file orchestration:

```sh
sbx run copilot . --name collect-play-achieve \
  --kit ./sandbox/cpa --kit sbx/git-identity \
  --publish 8080 --publish 15075 \
  --env UseArtifactsOutput=true \
  --env ArtifactsPath=/home/agent/.cache/collect-play-achieve/artifacts \
  --env npm_config_store_dir=/home/agent/.cache/pnpm/store
```

### Restore and check

Inside the sandbox, from the repository root:

```sh
dotnet tool restore
dotnet build api/CollectPlayAchieve.slnx
CI=true pnpm --dir web install --frozen-lockfile
pnpm --dir web exec playwright install chromium
(cd api && dotnet test --project CollectPlayAchieve.Api.Tests)
pnpm --dir web test:e2e
pnpm --dir web test:e2e:full
dotnet csharpier check ./api
pnpm --dir web lint
pnpm --dir web format:check
pnpm --dir web build
```

Workspace edits and frontend dependencies are shared with the host. .NET build
artifacts stay under the sandbox's `/home/agent/.cache/collect-play-achieve/artifacts`
to avoid sharing stale `bin`/`obj` files between host and sandbox builds.
pnpm's store stays under `/home/agent/.cache/pnpm/store`.
Playwright's project-matched Chromium stays under `/home/agent/.cache/ms-playwright`.
The full-stack browser tests start their own isolated Aspire app and data;
stop any existing instance of this AppHost before running them.
`CI=true` lets pnpm reinstall dependencies without a terminal prompt when its
host and sandbox stores differ. Git hook installation is intentionally manual
because it changes the host-mounted Git repository.

### Run the full app

Inside the sandbox:

```sh
aspire start --non-interactive \
  --apphost api/CollectPlayAchieve.AppHost --launch-profile sandbox
aspire wait api
aspire wait web
aspire wait gateway
aspire describe
```

The opt-in `sandbox` profile uses HTTP without host certificate setup. The
gateway serves the frontend and `/api/...` on sandbox port 8080. The dashboard
uses port 15075 and retains its login-token authentication.

On the host, discover the loopback mappings:

```sh
sbx ports collect-play-achieve
```

Open the host port mapped to 8080 for the app and the port mapped to 15075 for
the dashboard. Use the dashboard login token reported by Aspire; the
sandbox-internal dashboard URL itself is not the host-facing address.
Host ports are allocated dynamically and can change after a sandbox restart.
To choose a fixed mapping later, use `sbx ports collect-play-achieve --publish 8080:8080`.

Keep a Copilot session attached while developing. To keep the sandbox running
after disconnecting, run `sbx run --detach --name collect-play-achieve` on the
host. Stop the AppHost inside the sandbox:

```sh
aspire stop --non-interactive --apphost api/CollectPlayAchieve.AppHost
```

Then stop the sandbox on the host with `sbx stop collect-play-achieve`.
YARP uses the sandbox's private Docker daemon; no host Docker socket is needed.
Normal local Aspire launch profiles are unchanged.

### Updating and troubleshooting

Tools persist across sandbox restarts. To change the mixin, create a sandbox
with a new name, for example `sbx env run --name collect-play-achieve-new ./sbxenv.yaml`;
reattaching does not update an existing sandbox's kit.
The mixin uses a Debian 13 build base matching the Copilot workload, so its ICU
runtime libraries are included in the composed sandbox. Sandbox creation checks
that .NET and Aspire can start with ICU-backed globalization.

Tool defaults are in `sandbox/cpa/cpa.yaml`. Keep the Node default aligned
with `web/.node-version`, pnpm compatible with `web/pnpm-lock.yaml`, and Aspire
aligned with the AppHost SDK. The SDK default follows the latest stable .NET
11.0 channel when the installation layer is rebuilt; cached builds retain
their previously resolved SDK.

Validate the source kit with `sbx kit validate ./sandbox/cpa` (requires the
kit builder; `--offline` does not build v3 source kits). Inspect blocked runtime
requests with `sbx policy log collect-play-achieve`; add only required domains
to the mixin rather than disabling network isolation. Downloads during the
image build use the builder's network. Organization policies can still restrict
kit loading and runtime access.

## Git hooks

This repository uses [Husky.NET](https://alirezanet.github.io/Husky.Net/) to manage Git hooks.

To install the hooks locally, run:

```sh
dotnet tool restore
dotnet husky install
```

The pre-commit hook runs:

- CSharpier (`./api`)
- Prettier (`./web`)
- ESLint (`./web`)
