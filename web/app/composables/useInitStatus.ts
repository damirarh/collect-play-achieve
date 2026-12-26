export function useInitStatus() {
  const status = useState<"loading" | "error" | "available" | "unavailable">(
    "init-status",
    () => "loading",
  );
  const { status: authStatus } = useAuthSession();

  function destination(path: string) {
    if (status.value === "available") return "/init";
    if (status.value !== "unavailable") return null;
    if (authStatus.value === "signed-out") return "/login";
    if (
      authStatus.value === "signed-in" &&
      (path === "/login" || path === "/init")
    )
      return "/";
    return null;
  }

  return { status, destination };
}
