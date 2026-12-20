import { describe, expect, it } from "vitest";
import {
  isProblemDetails,
  isValidationProblemDetails,
} from "../../app/utils/problemDetails";

describe("API problem details", () => {
  it("recognizes problem objects without treating text or malformed details as problems", () => {
    expect(isProblemDetails({ detail: "Unavailable" })).toBe(true);
    expect(isProblemDetails({ detail: null })).toBe(true);
    expect(isProblemDetails("Bad gateway")).toBe(false);
    expect(isProblemDetails({ detail: 42 })).toBe(false);
  });

  it("recognizes field errors only when all messages are strings", () => {
    expect(
      isValidationProblemDetails({ errors: { username: ["Required"] } }),
    ).toBe(true);
    expect(isValidationProblemDetails({ detail: "Unavailable" })).toBe(false);
    expect(isValidationProblemDetails({ errors: { username: [42] } })).toBe(
      false,
    );
    expect(isValidationProblemDetails({ errors: "invalid" })).toBe(false);
  });
});
