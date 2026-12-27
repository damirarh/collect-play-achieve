# Basic branding

## Intent

Give Collect Play Achieve a recognizable identity in the browser and on the
login and administrator-registration pages.

## Design

- The browser title always contains "Collect Play Achieve", including initial
  loading and application errors. Named pages use
  "<page name> • Collect Play Achieve"; the home page uses "Home" and the
  registration page uses "Register administrator".
- Display the square logo immediately before the app name above the existing
  login and registration cards. Preserve their current forms and behavior.
- The logo uses nested, straight horizontal and vertical strokes: a C around
  a P, with an A in the P's lower-right open space. Use the selected palette:
  coral C, violet P, and green A. Adapt shades for light and dark themes. The
  selected sketch is a starting point; polish the logo during implementation.
- Use the same logo as the favicon, including at small sizes.
- Do not add a new site-wide navigation layout or change authentication flows.

## Approaches

Use a reusable brand component and matching SVG favicon, keeping their artwork
consistent and choosing shades suitable for both themes. A single shared image
would be simpler but makes theme-specific styling less controllable. Unrelated
page and favicon artwork would risk visual drift.

## Verification

Check titles during loading, errors, and navigation; check both branded pages,
theme presentation, and favicon delivery. Preserve existing frontend tests and
checks.
