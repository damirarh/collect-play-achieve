import { mountSuspended, registerEndpoint } from "@nuxt/test-utils/runtime";
import { createError } from "h3";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import App from "~/app.vue";

let available = true;
let failStatus = false;
let requests = 0;
const wrappers: Array<{ unmount: () => void }> = [];

registerEndpoint("/api/init/status", () => {
  requests++;
  if (failStatus) {
    throw createError({ statusCode: 500, statusMessage: "Unavailable" });
  }
  return { registrationAvailable: available };
});

registerEndpoint("/api/auth/me", () => {
  throw createError({ statusCode: 401 });
});

beforeEach(() => {
  available = true;
  failStatus = false;
  requests = 0;
  clearNuxtState("init-status");
});

afterEach(() => {
  for (const wrapper of wrappers.splice(0)) wrapper.unmount();
  clearNuxtState("init-status");
});

async function mountApp(route = "/") {
  const app = await mountSuspended(App, { route });
  wrappers.push(app);
  return app;
}

describe("initial setup", () => {
  it("shows registration on a direct login visit when available", async () => {
    const app = await mountApp("/login");

    await vi.waitFor(() => {
      expect(app.text()).toContain("Register");
    });
    expect(useRouter().currentRoute.value.path).toBe("/init");
    expect(requests).toBe(1);
  });

  it("shows login on a direct registration visit when unavailable", async () => {
    available = false;
    const app = await mountApp("/init");

    await vi.waitFor(() => {
      expect(app.text()).toContain("Login");
    });
    expect(useRouter().currentRoute.value.path).toBe("/login");
    expect(requests).toBe(1);
  });

  it("keeps registration open when navigating to login without another status check", async () => {
    const app = await mountApp("/init");
    await vi.waitFor(() => expect(app.text()).toContain("Register"));
    await useRouter().push("/login");
    expect(useRouter().currentRoute.value.path).toBe("/init");
    expect(requests).toBe(1);
  });

  it("shows a retry after a failed status request", async () => {
    failStatus = true;
    const app = await mountApp();

    await vi.waitFor(() => {
      expect(app.text()).toContain("Application not available");
    });
    failStatus = false;
    await app.get("button").trigger("click");
    await vi.waitFor(() => {
      expect(app.text()).toContain("Register");
    });
    expect(requests).toBe(2);
  });

  it("does not submit mismatched passwords", async () => {
    const app = await mountApp();
    await vi.waitFor(() => expect(app.text()).toContain("Register"));
    const fields = app.findAll("input");
    await fields[0]!.setValue("admin");
    await fields[1]!.setValue("Password123!");
    await fields[2]!.setValue("different");
    await app.get("form").trigger("submit");
    expect(app.text()).toContain("Passwords do not match");
  });
});
