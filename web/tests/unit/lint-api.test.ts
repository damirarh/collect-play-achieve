import { ESLint } from "eslint";
import { describe, expect, it } from "vitest";

describe("API client lint rule", () => {
  const eslint = new ESLint();

  it.each([
    "const { $api } = useNuxtApp();",
    'useNuxtApp().$api("/init/status");',
    'useNuxtApp()["$api"]("/init/status");',
    'const { "$api": client } = useNuxtApp();',
  ])("rejects direct API clients: %s", async (code) => {
    const [result] = await eslint.lintText(code, {
      filePath: "app/example.ts",
    });
    expect(
      result?.messages.some(
        (message) => message.ruleId === "no-restricted-syntax",
      ),
    ).toBe(true);
  });

  it("allows the useApi composable", async () => {
    const [result] = await eslint.lintText('useApi("/init/status");', {
      filePath: "app/example.ts",
    });
    expect(
      result?.messages.some(
        (message) => message.ruleId === "no-restricted-syntax",
      ),
    ).toBe(false);
  });

  it("applies the same restriction inside Vue components", async () => {
    const [result] = await eslint.lintText(
      "<script setup>const { $api } = useNuxtApp()</script>",
      { filePath: "app/example.vue" },
    );
    expect(
      result?.messages.some(
        (message) => message.ruleId === "no-restricted-syntax",
      ),
    ).toBe(true);
  });
});
