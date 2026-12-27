# Login and setup page layout

## Intent and scope

Give the login and initial administrator registration pages a simple,
consistent layout that works on desktop and mobile. Keep their existing
content, validation, submission, and navigation behavior unchanged.

## Approaches

- **Centered card (selected):** Use Nuxt UI's `UPageCard` to give each form
  a clear visual home while retaining the existing UI library's styling.
- **Centered form without a card:** Requires less visual framing, but gives
  the forms less separation from the page background.

## Design

Place each page's heading and single-column form inside a centered card with
a comfortable maximum width. On small screens the card and inputs fit the
viewport with side margins; on short screens the page can scroll. Give fields,
errors, and the submit button consistent spacing. Retain the existing headings,
field labels, error messages, and accessible form behavior.

Use the application's existing Nuxt UI and Tailwind styling. Verify both pages
at desktop and mobile widths and run the relevant frontend tests and checks.
Changes to the authenticated page, branding, and authentication behavior are
out of scope.
