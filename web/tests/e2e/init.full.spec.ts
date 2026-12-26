import { execFileSync } from "node:child_process";
import { realpathSync, statSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "@nuxt/test-utils/playwright";
import { validateIsolation } from "./isolation";

test("registers the first administrator through the gateway", async ({
  page,
  goto,
}) => {
  const target = process.env.E2E_GATEWAY_URL;
  const directory = process.env.E2E_TEST_DATA_DIR;
  const token = process.env.E2E_ISOLATION_TOKEN;
  if (!target || !directory || !token) {
    throw new Error(
      "An isolated gateway, test data directory, and token are required.",
    );
  }

  const apphost = fileURLToPath(
    new URL(
      "../../../api/CollectPlayAchieve.AppHost/CollectPlayAchieve.AppHost.csproj",
      import.meta.url,
    ),
  );
  function describe(resource: string) {
    return JSON.parse(
      execFileSync(
        "aspire",
        [
          "describe",
          resource,
          "--include-hidden",
          "--apphost",
          apphost,
          "--format",
          "Json",
          "--non-interactive",
        ],
        { encoding: "utf8" },
      ),
    ).resources[0];
  }
  validateIsolation({
    target,
    directory: realpathSync(directory),
    tempRoot: realpathSync(tmpdir()),
    token,
    launcher: describe("web-installer"),
    gateway: describe("gateway"),
  });
  expect(
    statSync(join(directory, "db", "collect-play-achieve.db")).isFile(),
  ).toBe(true);
  const status = await page.request.get(
    new URL("/api/init/status", target).href,
  );
  expect(status.ok()).toBe(true);
  expect((await status.json()).registrationAvailable).toBe(true);

  await goto("/", { waitUntil: "hydration" });
  await expect(page).toHaveURL(/\/init$/);
  await page.getByLabel("Username").fill("admin");
  await page.getByLabel("Password", { exact: true }).fill("Password123!");
  await page.getByLabel("Confirm password").fill("Password123!");
  await page.getByRole("button", { name: "Register" }).click();
  await expect(page).toHaveURL(/\/login$/);
  await page.reload({ waitUntil: "networkidle" });
  await expect(page.getByRole("heading", { name: "Login" })).toBeVisible();
  await page.getByLabel("Username").fill("admin");
  await page.getByLabel("Password", { exact: true }).fill("Password123!");
  await page.getByRole("button", { name: "Login" }).click();
  await expect(page).toHaveURL(/\/$/);
  await page.reload({ waitUntil: "networkidle" });
  await expect(page.getByRole("button", { name: "Logout" })).toBeVisible();
  await page.getByRole("button", { name: "Logout" }).click();
  await expect(page).toHaveURL(/\/login$/);
  await page.reload({ waitUntil: "networkidle" });
  await expect(page.getByRole("heading", { name: "Login" })).toBeVisible();
});
