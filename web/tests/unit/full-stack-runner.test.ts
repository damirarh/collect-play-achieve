import { describe, expect, it, vi } from "vitest";
import { runFullStack } from "../../scripts/full-stack-e2e";

function fixture() {
  const aspire = vi.fn(async (args: string[]) => {
    if (args[0] === "ps") return "[]";
    if (args[0] === "start") {
      return JSON.stringify({
        appHostPid: 123,
        appHostPath: "/repo/AppHost.csproj",
      });
    }
    if (args[0] === "describe") {
      return JSON.stringify({
        resources: [
          {
            displayName: "gateway",
            urls: [{ name: "https", url: "https://localhost:1234" }],
          },
        ],
      });
    }
    return "";
  });
  return {
    apphost: "/repo/AppHost.csproj",
    createDataDirectory: vi.fn(() => "/tmp/cpa-e2e-test"),
    removeDataDirectory: vi.fn(),
    token: "unique-token",
    aspire,
    playwright: vi.fn(async () => {}),
  };
}

describe("full-stack test runner", () => {
  it("runs the test against an isolated app and stops only its process", async () => {
    const deps = fixture();
    await runFullStack(deps);
    expect(deps.playwright).toHaveBeenCalledWith({
      E2E_GATEWAY_URL: "https://localhost:1234",
      E2E_TEST_DATA_DIR: "/tmp/cpa-e2e-test",
      E2E_ISOLATION_TOKEN: "unique-token",
    });
    expect(deps.aspire).toHaveBeenCalledWith(
      expect.arrayContaining([
        "stop",
        "--pid",
        "123",
        "--apphost",
        deps.apphost,
      ]),
    );
    expect(deps.removeDataDirectory).toHaveBeenCalledWith("/tmp/cpa-e2e-test");
  });

  it("stops and cleans up the test app when Playwright fails", async () => {
    const deps = fixture();
    deps.playwright.mockRejectedValueOnce(new Error("test failed"));
    await expect(runFullStack(deps)).rejects.toThrow("test failed");
    expect(deps.aspire).toHaveBeenCalledWith(
      expect.arrayContaining(["stop", "--pid", "123"]),
    );
    expect(deps.removeDataDirectory).toHaveBeenCalledOnce();
  });

  it("preserves test data if stopping the AppHost fails", async () => {
    const deps = fixture();
    const originalAspire = deps.aspire.getMockImplementation();
    if (!originalAspire) throw new Error("Missing Aspire fixture.");
    deps.aspire.mockImplementation(async (args) => {
      if (args[0] === "stop") throw new Error("stop failed");
      return originalAspire(args);
    });
    await expect(runFullStack(deps)).rejects.toThrow("stop failed");
    expect(deps.removeDataDirectory).not.toHaveBeenCalled();
  });

  it("does not start or delete anything when this AppHost is already running", async () => {
    const deps = fixture();
    deps.aspire.mockResolvedValueOnce(
      '[{"appHostPath":"/repo/AppHost.csproj","appHostPid":456}]',
    );
    await expect(runFullStack(deps)).rejects.toThrow("already running");
    expect(deps.createDataDirectory).not.toHaveBeenCalled();
    expect(deps.aspire).toHaveBeenCalledTimes(1);
  });

  it("does not interfere with a different running AppHost", async () => {
    const deps = fixture();
    deps.aspire.mockResolvedValueOnce(
      '[{"appHostPath":"/other/AppHost.csproj","appHostPid":456}]',
    );
    await runFullStack(deps);
    const calls = deps.aspire.mock.calls.map(([args]) => args);
    expect(calls.filter((args) => args[0] === "stop")).toEqual([
      ["stop", "--non-interactive", "--apphost", deps.apphost, "--pid", "123"],
    ]);
    for (const args of calls.filter((args) => args[0] !== "ps")) {
      expect(args[args.indexOf("--apphost") + 1]).toBe(deps.apphost);
    }
    expect(deps.playwright).toHaveBeenCalledOnce();
  });

  it("preserves test data if startup cannot identify its AppHost", async () => {
    const deps = fixture();
    deps.aspire
      .mockImplementationOnce(async () => "[]")
      .mockImplementationOnce(async () => "{}");
    await expect(runFullStack(deps)).rejects.toThrow("could not identify");
    expect(deps.removeDataDirectory).not.toHaveBeenCalled();
  });
});
