import { describe, expect, it } from "vitest";
import { validateIsolation } from "../e2e/isolation";

const valid = {
  target: "https://localhost:1234",
  directory: "/tmp/cpa-e2e-example",
  tempRoot: "/tmp",
  token: "test-token",
  launcher: {
    environment: {
      App__DataFolder: "/tmp/cpa-e2e-example",
      CPA_E2E_TEST_RUN: "test-token",
    },
  },
  gateway: { urls: [{ name: "https", url: "https://localhost:1234" }] },
};

describe("full-stack isolation", () => {
  it("accepts only a marked test AppHost with the matching temporary data directory", () => {
    expect(() => validateIsolation(valid)).not.toThrow();
    expect(() => validateIsolation({ ...valid, token: "" })).toThrow();
    expect(() =>
      validateIsolation({ ...valid, directory: "/home/user/data" }),
    ).toThrow();
    expect(() =>
      validateIsolation({ ...valid, target: "https://localhost:4321" }),
    ).toThrow();
    expect(() =>
      validateIsolation({
        ...valid,
        launcher: {
          environment: {
            ...valid.launcher.environment,
            CPA_E2E_TEST_RUN: "other",
          },
        },
      }),
    ).toThrow();
  });
});
