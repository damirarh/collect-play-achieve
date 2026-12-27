import { expect, test } from "@nuxt/test-utils/playwright";
import type { Locator } from "@playwright/test";

async function expectCentered(
  locator: Locator,
  screen: { width: number; height: number },
) {
  const bounds = await locator.boundingBox();
  expect(bounds).not.toBeNull();
  expect(
    Math.abs(bounds!.x + bounds!.width / 2 - screen.width / 2),
  ).toBeLessThan(2);
  expect(
    Math.abs(bounds!.y + bounds!.height / 2 - screen.height / 2),
  ).toBeLessThan(2);
}

for (const screen of [
  { name: "desktop", width: 1440, height: 900 },
  { name: "mobile", width: 320, height: 640 },
]) {
  test.describe(`status layout on ${screen.name}`, () => {
    test.describe("loading", () => {
      test.use({ javaScriptEnabled: false });

      test("centers the loading indicator", async ({ page, goto }) => {
        await page.setViewportSize({
          width: screen.width,
          height: screen.height,
        });
        await goto("/", { waitUntil: "load" });

        await expectCentered(page.getByText("Loading..."), screen);
      });
    });

    test("centers the error and retry action", async ({ page, goto }) => {
      await page.setViewportSize({
        width: screen.width,
        height: screen.height,
      });
      await page.route("**/api/init/status", (route) =>
        route.fulfill({ status: 500 }),
      );
      await goto("/", { waitUntil: "hydration" });

      const message = page.getByText("Application not available");
      await expect(message).toBeVisible();
      await expectCentered(message.locator(".."), screen);
      await expect(page.getByRole("button", { name: "Retry" })).toBeVisible();
    });
  });
}

for (const screen of [
  { name: "desktop", width: 1440, height: 900 },
  { name: "mobile", width: 320, height: 640 },
  { name: "short mobile", width: 320, height: 240 },
]) {
  for (const setup of [true, false]) {
    test(`${setup ? "registration" : "login"} fits a ${screen.name} viewport`, async ({
      page,
      goto,
    }) => {
      await page.setViewportSize({
        width: screen.width,
        height: screen.height,
      });
      await page.route("**/api/init/status", (route) =>
        route.fulfill({ json: { registrationAvailable: setup } }),
      );
      await page.route("**/api/auth/me", (route) =>
        route.fulfill({ status: 401 }),
      );
      await goto(setup ? "/init" : "/login", { waitUntil: "hydration" });

      const form = page.locator("form");
      await expect(form).toBeVisible();
      const bounds = await form.boundingBox();
      expect(bounds).not.toBeNull();
      expect(bounds!.width).toBeGreaterThan(200);
      expect(bounds!.width).toBeLessThanOrEqual(560);
      expect(bounds!.x).toBeGreaterThan(0);
      expect(bounds!.x + bounds!.width).toBeLessThan(screen.width);
      expect(
        Math.abs(bounds!.x * 2 + bounds!.width - screen.width),
      ).toBeLessThan(4);

      for (const input of await form.locator("input").all()) {
        const inputBounds = await input.boundingBox();
        expect(inputBounds!.width).toBeGreaterThanOrEqual(bounds!.width - 2);
      }

      expect(
        await page.evaluate(
          () => document.documentElement.scrollWidth <= window.innerWidth,
        ),
      ).toBe(true);
      const button = page.getByRole("button", {
        name: setup ? "Register" : "Login",
      });
      await button.scrollIntoViewIfNeeded();
      await expect(button).toBeInViewport();
    });
  }
}
