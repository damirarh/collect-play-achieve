import { expect, test } from "@nuxt/test-utils/playwright";

test.describe("server rendering", () => {
  test.use({ javaScriptEnabled: false });

  test("renders the loading shell without a browser API request", async ({
    page,
    goto,
  }) => {
    let statusRequests = 0;
    page.on("request", (request) => {
      if (request.url().includes("/api/init/status")) statusRequests++;
    });
    await goto("/", { waitUntil: "load" });
    await expect(page.getByText("Loading...")).toBeVisible();
    await expect(page).toHaveTitle("Collect Play Achieve");
    expect(statusRequests).toBe(0);
  });
});

test("direct login entry opens registration when available", async ({
  page,
  goto,
}) => {
  let requests = 0;
  let sessionRequests = 0;
  await page.route("**/api/auth/me", (route) => {
    sessionRequests++;
    return route.fulfill({ status: 401 });
  });
  await page.route("**/api/init/status", async (route) => {
    requests++;
    await route.fulfill({ json: { registrationAvailable: true } });
  });
  await goto("/login", { waitUntil: "hydration" });
  await expect(page).toHaveURL(/\/init$/);
  await expect(
    page.getByRole("heading", { name: "Register administrator" }),
  ).toBeVisible();
  expect(requests).toBe(1);
  expect(sessionRequests).toBe(0);
});

test("direct registration entry opens login when unavailable", async ({
  page,
  goto,
}) => {
  await page.route("**/api/auth/me", (route) => route.fulfill({ status: 401 }));
  await page.route("**/api/init/status", (route) =>
    route.fulfill({ json: { registrationAvailable: false } }),
  );
  await goto("/init", { waitUntil: "hydration" });
  await expect(page).toHaveURL(/\/login$/);
  await expect(page.getByRole("heading", { name: "Login" })).toBeVisible();
});

test("failed status checks can be retried", async ({ page, goto }) => {
  let requests = 0;
  await page.route("**/api/init/status", (route) => {
    requests++;
    return requests === 1
      ? route.fulfill({ status: 500 })
      : route.fulfill({ json: { registrationAvailable: true } });
  });
  await goto("/", { waitUntil: "hydration" });
  await expect(page.getByText("Application not available")).toBeVisible();
  await expect(page).toHaveTitle("Collect Play Achieve");
  await page.getByRole("button", { name: "Retry" }).click();
  await expect(page).toHaveURL(/\/init$/);
  await expect(page).toHaveTitle(
    "Register administrator • Collect Play Achieve",
  );
  expect(requests).toBe(2);
});

test("registration validates passwords and submits only the credentials", async ({
  page,
  goto,
}) => {
  let statusRequests = 0;
  let registerRequests = 0;
  await page.route("**/api/init/status", (route) => {
    statusRequests++;
    return route.fulfill({ json: { registrationAvailable: true } });
  });
  await page.route("**/api/init/register", (route) => {
    registerRequests++;
    expect(route.request().postDataJSON()).toEqual({
      username: "admin",
      password: "Password123!",
    });
    return route.fulfill({ status: 204 });
  });
  await goto("/", { waitUntil: "hydration" });
  await page.getByLabel("Username").fill("admin");
  await page.getByLabel("Password", { exact: true }).fill("Password123!");
  await page.getByLabel("Confirm password").fill("different");
  await page.getByRole("button", { name: "Register" }).click();
  await expect(page.getByText("Passwords do not match.")).toBeVisible();
  expect(registerRequests).toBe(0);
  await page.getByLabel("Confirm password").fill("Password123!");
  await page.getByRole("button", { name: "Register" }).click();
  await expect(page).toHaveURL(/\/login$/);
  expect(registerRequests).toBe(1);
  expect(statusRequests).toBe(1);
});

test("registration displays field and conflict errors", async ({
  page,
  goto,
}) => {
  await page.route("**/api/init/status", (route) =>
    route.fulfill({ json: { registrationAvailable: true } }),
  );
  let attempts = 0;
  await page.route("**/api/init/register", (route) => {
    attempts++;
    return attempts === 1
      ? route.fulfill({
          status: 400,
          json: {
            errors: {
              username: ["Invalid username", "Username is too short"],
              password: ["Weak password", "Password is too short"],
            },
          },
        })
      : route.fulfill({
          status: 409,
          json: { detail: "Registration is no longer available." },
        });
  });
  await goto("/init", { waitUntil: "hydration" });
  await page.getByLabel("Username").fill("admin");
  await page.getByLabel("Password", { exact: true }).fill("bad");
  await page.getByLabel("Confirm password").fill("bad");
  await page.getByRole("button", { name: "Register" }).click();
  await expect(
    page.getByText("Invalid username", { exact: true }),
  ).toBeVisible();
  await expect(
    page.getByText("Username is too short", { exact: true }),
  ).toBeVisible();
  await expect(page.getByText("Weak password", { exact: true })).toBeVisible();
  await expect(
    page.getByText("Password is too short", { exact: true }),
  ).toBeVisible();
  await page.getByRole("button", { name: "Register" }).click();
  await expect(page.getByRole("alert")).toContainText(
    "Registration is no longer available.",
  );
  await expect(page).toHaveURL(/\/init$/);
});

test("pending registration cannot be submitted twice and network errors are visible", async ({
  page,
  goto,
}) => {
  await page.route("**/api/init/status", (route) =>
    route.fulfill({ json: { registrationAvailable: true } }),
  );
  let requests = 0;
  let release: (() => void) | undefined;
  const pending = new Promise<void>((resolve) => {
    release = resolve;
  });
  await page.route("**/api/init/register", async (route) => {
    requests++;
    await pending;
    await route.abort();
  });
  await goto("/init", { waitUntil: "hydration" });
  await page.getByLabel("Username").fill("admin");
  await page.getByLabel("Password", { exact: true }).fill("Password123!");
  await page.getByLabel("Confirm password").fill("Password123!");
  const button = page.getByRole("button", { name: "Register" });
  await button.click();
  await expect(button).toBeDisabled();
  await page.locator("form").dispatchEvent("submit");
  expect(requests).toBe(1);
  release?.();
  await expect(page.getByRole("alert")).toContainText("Registration failed");
  await expect(button).toBeEnabled();
  await expect(page).toHaveURL(/\/init$/);
});

test("non-JSON server errors remain visible", async ({ page, goto }) => {
  await page.route("**/api/init/status", (route) =>
    route.fulfill({ json: { registrationAvailable: true } }),
  );
  await page.route("**/api/init/register", (route) =>
    route.fulfill({
      status: 502,
      contentType: "text/plain",
      body: "Bad gateway",
    }),
  );
  await goto("/init", { waitUntil: "hydration" });
  await page.getByLabel("Username").fill("admin");
  await page.getByLabel("Password", { exact: true }).fill("Password123!");
  await page.getByLabel("Confirm password").fill("Password123!");
  await page.getByRole("button", { name: "Register" }).click();
  await expect(page.getByRole("alert")).toContainText("Registration failed");
});
