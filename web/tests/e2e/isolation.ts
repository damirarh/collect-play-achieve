import { basename, dirname, resolve } from "node:path";

export function validateIsolation(options: {
  target: string;
  directory: string;
  tempRoot: string;
  token: string;
  launcher: { environment: Record<string, string> };
  gateway: { urls: { name: string; url: string }[] };
}): void {
  const { target, directory, tempRoot, token, launcher, gateway } = options;
  const url = new URL(target);
  if (
    url.protocol !== "https:" ||
    url.hostname !== "localhost" ||
    url.pathname !== "/" ||
    url.search ||
    url.hash ||
    dirname(resolve(directory)) !== resolve(tempRoot) ||
    !basename(directory).startsWith("cpa-e2e-") ||
    !token ||
    launcher.environment.App__DataFolder !== directory ||
    launcher.environment.CPA_E2E_TEST_RUN !== token ||
    !gateway.urls.some(
      (endpoint) => endpoint.name === "https" && endpoint.url === url.origin,
    )
  ) {
    throw new Error("Full-stack test target is not an isolated test AppHost.");
  }
}
