import { execFile, spawn } from "node:child_process";
import { randomUUID } from "node:crypto";
import { mkdtempSync, realpathSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";
import { promisify } from "node:util";

export interface FullStackDependencies {
  apphost: string;
  token: string;
  createDataDirectory: () => string;
  removeDataDirectory: (directory: string) => void;
  aspire: (args: string[], env?: Record<string, string>) => Promise<string>;
  playwright: (env: Record<string, string>) => Promise<void>;
}

function jsonOutput(output: string): unknown {
  const start = output.search(/^[[{]/m);
  if (start < 0) throw new Error("Aspire did not return JSON.");
  return JSON.parse(output.slice(start));
}

export async function runFullStack(deps: FullStackDependencies): Promise<void> {
  const running = jsonOutput(
    await deps.aspire(["ps", "--format", "Json", "--non-interactive"]),
  );
  if (!Array.isArray(running))
    throw new Error("Unexpected Aspire process list.");
  if (
    running.some(
      (host) =>
        !host ||
        typeof host !== "object" ||
        typeof host.appHostPath !== "string" ||
        resolve(host.appHostPath) === resolve(deps.apphost),
    )
  ) {
    throw new Error(
      "This Aspire AppHost is already running or cannot be identified; stop it before running this test.",
    );
  }

  const directory = deps.createDataDirectory();
  let startAttempted = false;
  let pid: number | undefined;
  let failure: unknown;
  try {
    startAttempted = true;
    const started = jsonOutput(
      await deps.aspire(
        [
          "start",
          "--isolated",
          "--non-interactive",
          "--apphost",
          deps.apphost,
          "--format",
          "Json",
        ],
        { App__DataFolder: directory, CPA_E2E_TEST_RUN: deps.token },
      ),
    );
    if (
      !started ||
      typeof started !== "object" ||
      !("appHostPid" in started) ||
      !Number.isSafeInteger(started.appHostPid) ||
      Number(started.appHostPid) <= 0 ||
      !("appHostPath" in started) ||
      started.appHostPath !== deps.apphost
    ) {
      // noinspection ExceptionCaughtLocallyJS throw-catch is used to ensure cleanup below
      throw new Error("Aspire could not identify the test AppHost.");
    }
    pid = Number(started.appHostPid);
    for (const resource of ["api", "gateway"]) {
      await deps.aspire([
        "wait",
        resource,
        "--apphost",
        deps.apphost,
        "--non-interactive",
        "--timeout",
        "120",
      ]);
    }
    const result = jsonOutput(
      await deps.aspire([
        "describe",
        "gateway",
        "--apphost",
        deps.apphost,
        "--format",
        "Json",
        "--non-interactive",
      ]),
    );
    if (
      !result ||
      typeof result !== "object" ||
      !("resources" in result) ||
      !Array.isArray(result.resources)
    ) {
      // noinspection ExceptionCaughtLocallyJS throw-catch is used to ensure cleanup below
      throw new Error("Aspire did not return gateway resources.");
    }
    const gateway = result.resources.find(
      (resource) => resource.displayName === "gateway",
    );
    const target = gateway?.urls?.find(
      (endpoint: { name: string }) => endpoint.name === "https",
    )?.url;
    if (typeof target !== "string")
      // noinspection ExceptionCaughtLocallyJS throw-catch is used to ensure cleanup below
      throw new Error("Aspire did not return an HTTPS gateway URL.");
    await deps.playwright({
      E2E_GATEWAY_URL: target,
      E2E_TEST_DATA_DIR: directory,
      E2E_ISOLATION_TOKEN: deps.token,
    });
  } catch (error) {
    failure = error;
  }

  if (pid) {
    try {
      await deps.aspire([
        "stop",
        "--non-interactive",
        "--apphost",
        deps.apphost,
        "--pid",
        String(pid),
      ]);
    } catch (error) {
      throw new AggregateError(
        failure ? [failure, error] : [error],
        `Could not stop test AppHost ${pid}; test data remains at ${directory}: ${error instanceof Error ? error.message : String(error)}`,
        { cause: error },
      );
    }
    deps.removeDataDirectory(directory);
  } else if (startAttempted) {
    throw new Error(
      `Aspire could not identify the test AppHost; test data remains at ${directory}.`,
      { cause: failure },
    );
  } else {
    deps.removeDataDirectory(directory);
  }
  if (failure) throw failure;
}

const execFileAsync = promisify(execFile);

async function main() {
  const webRoot = resolve(dirname(fileURLToPath(import.meta.url)), "..");
  const apphost = resolve(
    webRoot,
    "../api/CollectPlayAchieve.AppHost/CollectPlayAchieve.AppHost.csproj",
  );
  const controller = new AbortController();
  for (const signal of ["SIGINT", "SIGTERM"] as const) {
    process.on(signal, () => controller.abort());
  }

  await runFullStack({
    apphost,
    token: randomUUID(),
    createDataDirectory: () =>
      mkdtempSync(join(realpathSync(tmpdir()), "cpa-e2e-")),
    removeDataDirectory: (directory) => rmSync(directory, { recursive: true }),
    aspire: async (args, env) => {
      const { stdout } = await execFileAsync("aspire", args, {
        cwd: webRoot,
        env: { ...process.env, ...env },
        signal: args[0] === "stop" ? undefined : controller.signal,
      });
      return stdout;
    },
    playwright: (env) =>
      new Promise<void>((resolvePromise, reject) => {
        const child = spawn(
          process.execPath,
          [
            join(webRoot, "node_modules/@playwright/test/cli.js"),
            "test",
            "--project=full-stack",
          ],
          {
            cwd: webRoot,
            env: { ...process.env, ...env },
            stdio: "inherit",
            signal: controller.signal,
          },
        );
        child.once("error", reject);
        child.once("exit", (code) => {
          if (code === 0) resolvePromise();
          else reject(new Error(`Playwright exited with code ${code}.`));
        });
      }),
  });
}

// Only run the CLI when executed directly; tests import this module.
if (
  process.argv[1] &&
  import.meta.url === pathToFileURL(resolve(process.argv[1])).href
) {
  main().catch((error: unknown) => {
    console.error(error);
    process.exitCode = 1;
  });
}
