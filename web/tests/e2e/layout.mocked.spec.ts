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

      const brand = page
        .getByRole("main")
        .getByText("Collect Play Achieve", { exact: true });
      await expect(brand).toBeVisible();
      const logo = brand.locator("xpath=preceding-sibling::*[1]");
      await expect(logo).toHaveAttribute("aria-hidden", "true");
      const brandBounds = await brand.boundingBox();
      const headingBounds = await page
        .getByRole("heading", {
          name: setup ? "Register administrator" : "Login",
        })
        .boundingBox();
      expect(brandBounds!.y + brandBounds!.height).toBeLessThan(
        headingBounds!.y,
      );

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

for (const colorScheme of ["light", "dark"] as const) {
  test(`brand logo is visible in ${colorScheme} mode`, async ({
    page,
    goto,
  }) => {
    await page.emulateMedia({ colorScheme });
    await page.route("**/api/init/status", (route) =>
      route.fulfill({ json: { registrationAvailable: true } }),
    );
    await goto("/init", { waitUntil: "hydration" });

    const logo = page
      .getByRole("main")
      .getByText("Collect Play Achieve", { exact: true })
      .locator("xpath=preceding-sibling::*[1]");
    await expect(logo).toBeVisible();
    const paths = logo.locator("path");
    await expect(paths).toHaveCount(3);
    const colors = await paths.evaluateAll((elements) =>
      elements.map((element) => getComputedStyle(element).stroke),
    );
    expect(new Set(colors).size).toBe(3);
    expect(colors).not.toContain("none");
  });
}

test("logo letters align with equal spacing inside the C", async ({
  page,
  goto,
}) => {
  await page.route("**/api/init/status", (route) =>
    route.fulfill({ json: { registrationAvailable: true } }),
  );
  await goto("/init", { waitUntil: "hydration" });
  const paths = page
    .getByRole("main")
    .getByText("Collect Play Achieve", { exact: true })
    .locator("xpath=preceding-sibling::*[1]")
    .locator("path");
  await expect(paths).toHaveCount(3);
  const [c, p, a] = await paths.evaluateAll((elements) =>
    elements.map((element) => {
      const { x, y, width, height } = (element as SVGGraphicsElement).getBBox();
      return { x, y, width, height };
    }),
  );
  expect(a!.x + a!.width).toBeCloseTo(p!.x + p!.width);
  expect(a!.y + a!.height).toBeCloseTo(p!.y + p!.height);
  const gap = p!.x - c!.x;
  expect(p!.y - c!.y).toBeCloseTo(gap);
  expect(c!.x + c!.width - (p!.x + p!.width)).toBeCloseTo(gap);
  expect(c!.y + c!.height - (p!.y + p!.height)).toBeCloseTo(gap);
});

test("the A has a visible window above its crossbar", async ({
  page,
  goto,
}) => {
  await page.route("**/api/init/status", (route) =>
    route.fulfill({ json: { registrationAvailable: true } }),
  );
  await goto("/init", { waitUntil: "hydration" });
  const letter = page
    .getByRole("main")
    .getByText("Collect Play Achieve", { exact: true })
    .locator("xpath=preceding-sibling::*[1]")
    .locator("path")
    .nth(2);
  const windowIsClear = await letter.evaluate((element) => {
    const path = element as SVGGeometryElement;
    const bounds = path.getBBox();
    const stroke = parseFloat(getComputedStyle(path).strokeWidth);
    return !path.isPointInStroke(
      new DOMPoint(bounds.x + bounds.width / 2, bounds.y + stroke / 2 + 1),
    );
  });
  expect(windowIsClear).toBe(true);
});

test("favicon serves the square three-letter logo", async ({ page, goto }) => {
  await goto("/", { waitUntil: "load" });
  const icon = page.locator('link[rel="icon"]');
  await expect(icon).toHaveAttribute("href", "/favicon.svg");
  const response = await page.request.get(
    new URL("/favicon.svg", page.url()).href,
  );
  expect(response.ok()).toBe(true);
  expect(response.headers()["content-type"]).toContain("image/svg+xml");
  const svg = await response.text();
  const details = await page.evaluate((source) => {
    const document = new DOMParser().parseFromString(source, "image/svg+xml");
    return {
      viewBox: document.documentElement.getAttribute("viewBox"),
      paths: document.querySelectorAll("path").length,
    };
  }, svg);
  const viewBox = details.viewBox!.split(/\s+/).map(Number);
  expect(viewBox[2]).toBe(viewBox[3]);
  expect(details.paths).toBe(3);
});

test("favicon uses the same letter shapes as the page logo", async ({
  page,
  goto,
}) => {
  await page.route("**/api/init/status", (route) =>
    route.fulfill({ json: { registrationAvailable: true } }),
  );
  await goto("/init", { waitUntil: "hydration" });
  const logoPaths = await page
    .getByRole("main")
    .getByText("Collect Play Achieve", { exact: true })
    .locator("xpath=preceding-sibling::*[1]")
    .locator("path")
    .evaluateAll((paths) => paths.map((path) => path.getAttribute("d")));
  const response = await page.request.get(
    new URL("/favicon.svg", page.url()).href,
  );
  const faviconPaths = await page.evaluate(
    (source) => {
      const svg = new DOMParser().parseFromString(source, "image/svg+xml");
      return [...svg.querySelectorAll("path")].map((path) =>
        path.getAttribute("d"),
      );
    },
    await response.text(),
  );
  expect(faviconPaths).toEqual(logoPaths);
});
