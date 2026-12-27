import { existsSync } from "node:fs";
import { fileURLToPath } from "node:url";

const apiSchema = "../api/CollectPlayAchieve.Api/obj/openapi/v1.json";
if (!existsSync(fileURLToPath(new URL(apiSchema, import.meta.url)))) {
  throw new Error(
    "OpenAPI schema not found. Build the API before preparing Nuxt.",
  );
}

// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  compatibilityDate: "2025-07-15",
  app: {
    head: {
      title: "Collect Play Achieve",
      link: [{ rel: "icon", type: "image/svg+xml", href: "/favicon.svg" }],
    },
  },
  devtools: { enabled: true },
  modules: ["@nuxt/eslint", "@nuxt/ui", "nuxt-open-fetch"],
  css: ["~/assets/css/main.css"],
  openFetch: {
    clients: {
      api: {
        schema: apiSchema,
        baseURL: "/api",
      },
    },
  },
  vite: {
    server: {
      allowedHosts: ["aspire.dev.internal"],
    },
  },
});
