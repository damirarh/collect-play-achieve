export function useInitStatus() {
  const status = useState<"loading" | "error" | "available" | "unavailable">(
    "init-status",
    () => "loading",
  );
  const destination = computed(() => {
    if (status.value === "available") return "/init";
    if (status.value === "unavailable") return "/login";
    return null;
  });

  return { status, destination };
}
