import { expect, test } from "@nuxt/test-utils/playwright";

const user = { username: "admin", isAdmin: true };

test.beforeEach(async ({ page }) => {
  await page.route("**/api/init/status", (route) =>
    route.fulfill({ json: { registrationAvailable: false } }),
  );
});

for (const path of ["/", "/init"]) {
  test(`signed-out direct entry at ${path} opens login`, async ({
    page,
    goto,
  }) => {
    await page.route("**/api/auth/me", (route) =>
      route.fulfill({ status: 401 }),
    );
    await goto(path, { waitUntil: "hydration" });
    await expect(page).toHaveURL(/\/login$/);
    await expect(page.getByLabel("Username")).toBeVisible();
  });
}

for (const path of ["/login", "/init"]) {
  test(`signed-in direct entry at ${path} opens main and survives reload`, async ({
    page,
    goto,
  }) => {
    await page.route("**/api/auth/me", (route) =>
      route.fulfill({ json: user }),
    );
    await goto(path, { waitUntil: "hydration" });
    await expect(page).toHaveURL(/\/$/);
    await expect(page.getByRole("button", { name: "Logout" })).toBeVisible();
    await page.reload();
    await expect(page).toHaveURL(/\/$/);
    await expect(page.getByRole("button", { name: "Logout" })).toBeVisible();
  });
}

for (const failure of ["server", "network"] as const) {
  test(`session ${failure} failure is retryable`, async ({ page, goto }) => {
    let attempts = 0;
    await page.route("**/api/auth/me", (route) => {
      attempts++;
      if (attempts > 1) return route.fulfill({ json: user });
      return failure === "server"
        ? route.fulfill({ status: 500 })
        : route.abort();
    });
    await goto("/", { waitUntil: "hydration" });
    await expect(page.getByText("Application not available")).toBeVisible();
    await page.getByRole("button", { name: "Retry" }).click();
    await expect(page.getByRole("button", { name: "Logout" })).toBeVisible();
  });
}

for (const malformed of [
  {},
  [],
  { ...user, username: null },
  { ...user, username: 123 },
  { ...user, isAdmin: "true" },
]) {
  test(`malformed session response ${JSON.stringify(malformed)} is retryable`, async ({
    page,
    goto,
  }) => {
    let attempts = 0;
    await page.route("**/api/auth/me", (route) =>
      route.fulfill({ json: ++attempts === 1 ? malformed : user }),
    );
    await goto("/", { waitUntil: "hydration" });
    await expect(page.getByText("Application not available")).toBeVisible();
    await page.getByRole("button", { name: "Retry" }).click();
    await expect(page.getByRole("button", { name: "Logout" })).toBeVisible();
  });
}

test("login and logout update the session", async ({ page, goto }) => {
  let signedIn = false;
  await page.route("**/api/auth/me", (route) =>
    signedIn ? route.fulfill({ json: user }) : route.fulfill({ status: 401 }),
  );
  await page.route("**/api/auth/login", (route) => {
    expect(route.request().postDataJSON()).toEqual({
      username: "admin",
      password: "Password123!",
    });
    signedIn = true;
    return route.fulfill({ status: 204 });
  });
  await page.route("**/api/auth/logout", (route) => {
    signedIn = false;
    return route.fulfill({ status: 204 });
  });
  await goto("/", { waitUntil: "hydration" });
  await expect(page).toHaveTitle("Login • Collect Play Achieve");
  await page.getByLabel("Username").fill("admin");
  await page.getByLabel("Password", { exact: true }).fill("Password123!");
  await page.getByRole("button", { name: "Login" }).click();
  await expect(page).toHaveURL(/\/$/);
  await expect(page).toHaveTitle("Home • Collect Play Achieve");
  await page.getByRole("button", { name: "Logout" }).click();
  await expect(page).toHaveURL(/\/login$/);
  await expect(page).toHaveTitle("Login • Collect Play Achieve");
});

test("nonexistent page retains the application name in its title", async ({
  page,
  goto,
}) => {
  await page.route("**/api/auth/me", (route) => route.fulfill({ json: user }));
  await goto("/nonexistent", { waitUntil: "hydration" });
  await expect(page).toHaveTitle(/Collect Play Achieve/);
});

test("login displays validation and general failures without losing input", async ({
  page,
  goto,
}) => {
  await page.route("**/api/auth/me", (route) => route.fulfill({ status: 401 }));
  let attempts = 0;
  await page.route("**/api/auth/login", (route) => {
    attempts++;
    if (attempts === 1)
      return route.fulfill({
        status: 400,
        json: {
          errors: {
            username: ["Name required", "Name invalid"],
            password: ["Password required"],
          },
        },
      });
    if (attempts === 2)
      return route.fulfill({
        status: 401,
        json: { detail: "Invalid username or password." },
      });
    return route.fulfill({
      status: 502,
      contentType: "text/plain",
      body: "Bad gateway",
    });
  });
  await goto("/login", { waitUntil: "hydration" });
  await page.getByLabel("Username").fill("admin");
  await page.getByLabel("Password", { exact: true }).fill("bad");
  const submit = page.getByRole("button", { name: "Login" });
  await submit.click();
  await expect(page.getByText("Name required")).toBeVisible();
  await expect(page.getByText("Name invalid")).toBeVisible();
  await expect(page.getByText("Password required")).toBeVisible();
  await submit.click();
  await expect(page.getByRole("alert")).toContainText(
    "Invalid username or password.",
  );
  await submit.click();
  await expect(page.getByRole("alert")).toContainText("Login failed");
  await expect(page.getByLabel("Username")).toHaveValue("admin");
  await expect(page.getByLabel("Password", { exact: true })).toHaveValue("bad");
});

test("pending login cannot be submitted twice and network errors are visible", async ({
  page,
  goto,
}) => {
  await page.route("**/api/auth/me", (route) => route.fulfill({ status: 401 }));
  let attempts = 0;
  let release: (() => void) | undefined;
  const pending = new Promise<void>((resolve) => {
    release = resolve;
  });
  await page.route("**/api/auth/login", async (route) => {
    attempts++;
    await pending;
    await route.abort();
  });
  await goto("/login", { waitUntil: "hydration" });
  await page.getByLabel("Username").fill("admin");
  await page.getByLabel("Password", { exact: true }).fill("bad");
  const submit = page.getByRole("button", { name: "Login" });
  await submit.click();
  await expect(submit).toBeDisabled();
  await page.locator("form").dispatchEvent("submit");
  expect(attempts).toBe(1);
  release?.();
  await expect(page.getByRole("alert")).toContainText("Login failed");
});

test("session failure after login is retryable", async ({ page, goto }) => {
  let attempts = 0;
  await page.route("**/api/auth/me", (route) => {
    attempts++;
    if (attempts === 1) return route.fulfill({ status: 401 });
    if (attempts === 2) return route.fulfill({ status: 500 });
    return route.fulfill({ json: user });
  });
  await page.route("**/api/auth/login", (route) =>
    route.fulfill({ status: 204 }),
  );
  await goto("/login", { waitUntil: "hydration" });
  await page.getByLabel("Username").fill("admin");
  await page.getByLabel("Password", { exact: true }).fill("Password123!");
  await page.getByRole("button", { name: "Login" }).click();
  await expect(page.getByText("Application not available")).toBeVisible();
  await page.getByRole("button", { name: "Retry" }).click();
  await expect(page).toHaveURL(/\/$/);
});

for (const failure of [401, 500, "network"] as const) {
  test(`logout handles ${failure}`, async ({ page, goto }) => {
    await page.route("**/api/auth/me", (route) =>
      route.fulfill({ json: user }),
    );
    await page.route("**/api/auth/logout", (route) =>
      failure === "network"
        ? route.abort()
        : route.fulfill({ status: failure }),
    );
    await goto("/", { waitUntil: "hydration" });
    await page.getByRole("button", { name: "Logout" }).click();
    if (failure === 401) {
      await expect(page).toHaveURL(/\/login$/);
    } else {
      await expect(page).toHaveURL(/\/$/);
      await expect(page.getByRole("alert")).toContainText("Logout failed");
      await expect(page.getByRole("button", { name: "Logout" })).toBeEnabled();
    }
  });
}
