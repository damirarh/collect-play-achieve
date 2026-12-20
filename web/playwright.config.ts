import { fileURLToPath } from "node:url";
import { defineConfig, devices } from "@playwright/test";
import type { ConfigOptions } from "@nuxt/test-utils/playwright";

const rootDir = fileURLToPath(new URL(".", import.meta.url));

export default defineConfig<ConfigOptions>({
  testDir: "./tests/e2e",
  projects: [
    {
      name: "mocked",
      testMatch: "**/*.mocked.spec.ts",
      use: { ...devices["Desktop Chrome"], nuxt: { rootDir } },
    },
    {
      name: "full-stack",
      testMatch: "**/*.full.spec.ts",
      use: {
        ...devices["Desktop Chrome"],
        ignoreHTTPSErrors: true,
        nuxt: {
          rootDir,
          host: process.env.E2E_GATEWAY_URL || "http://127.0.0.1:9",
        },
      },
    },
  ],
});
