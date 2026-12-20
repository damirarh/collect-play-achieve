import type { components } from "#open-fetch-schemas/api";

type ProblemDetails = Pick<components["schemas"]["ProblemDetails"], "detail">;
type ValidationProblemDetails = ProblemDetails &
  Pick<components["schemas"]["HttpValidationProblemDetails"], "errors">;

export function isProblemDetails(value: unknown): value is ProblemDetails {
  return (
    value !== null &&
    typeof value === "object" &&
    !Array.isArray(value) &&
    (!("detail" in value) ||
      value.detail == null ||
      typeof value.detail === "string")
  );
}

export function isValidationProblemDetails(
  value: unknown,
): value is ValidationProblemDetails {
  if (!isProblemDetails(value) || !("errors" in value)) return false;
  const errors = value.errors;
  return (
    errors !== null &&
    typeof errors === "object" &&
    !Array.isArray(errors) &&
    Object.values(errors).every(
      (messages) =>
        Array.isArray(messages) &&
        messages.every((message) => typeof message === "string"),
    )
  );
}
