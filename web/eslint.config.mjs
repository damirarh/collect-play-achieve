import withNuxt from "./.nuxt/eslint.config.mjs";

export default withNuxt({
  files: ["app/**/*.{js,ts,vue}"],
  rules: {
    "no-restricted-syntax": [
      "error",
      {
        selector: 'Identifier[name="$api"]',
        message: "Use the useApi composable instead of the $api client.",
      },
      {
        selector: 'MemberExpression[computed=true][property.value="$api"]',
        message: "Use the useApi composable instead of the $api client.",
      },
      {
        selector: 'Property[key.value="$api"]',
        message: "Use the useApi composable instead of the $api client.",
      },
    ],
  },
});
