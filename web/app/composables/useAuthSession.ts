import type { components } from "#open-fetch-schemas/api";

type CurrentUser = components["schemas"]["CurrentUserResponse"];
type AuthStatus = "unknown" | "loading" | "signed-in" | "signed-out" | "error";

function isCurrentUser(value: unknown): value is CurrentUser {
  if (!value || typeof value !== "object" || Array.isArray(value)) return false;
  const user = value as Record<string, unknown>;
  return typeof user.username === "string" && typeof user.isAdmin === "boolean";
}

export function useAuthSession() {
  const user = useState<CurrentUser | null>("auth-user", () => null);
  const status = useState<AuthStatus>("auth-status", () => "unknown");
  const {
    execute: fetchCurrentUser,
    data: currentUser,
    error: currentUserError,
  } = useApi("/auth/me", {
    immediate: false,
    server: false,
    watch: false,
    retry: 0,
  });

  function clear() {
    user.value = null;
    status.value = "signed-out";
  }

  async function refresh() {
    status.value = "loading";
    await fetchCurrentUser();
    if (currentUserError.value) {
      user.value = null;
      if (currentUserError.value.statusCode === 401) {
        status.value = "signed-out";
      } else {
        status.value = "error";
      }
      return;
    }
    if (!isCurrentUser(currentUser.value)) {
      user.value = null;
      status.value = "error";
      return;
    }
    user.value = currentUser.value;
    status.value = "signed-in";
  }

  return { user, status, refresh, clear };
}
