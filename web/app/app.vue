<script setup lang="ts">
useHead({
  titleTemplate: (title) =>
    title && title !== "Collect Play Achieve"
      ? `${title} • Collect Play Achieve`
      : "Collect Play Achieve",
});

const { status, destination } = useInitStatus();
const { status: authStatus, refresh: refreshSession } = useAuthSession();
const route = useRoute();
const {
  execute: fetchStatus,
  data: statusResponse,
  error: statusError,
} = useApi("/init/status", {
  immediate: false,
  server: false,
  watch: false,
  retry: 0,
});

async function checkStatus() {
  status.value = "loading";
  await fetchStatus();
  if (
    statusError.value ||
    typeof statusResponse.value?.registrationAvailable !== "boolean"
  ) {
    status.value = "error";
    return;
  }
  status.value = statusResponse.value.registrationAvailable
    ? "available"
    : "unavailable";
  if (status.value === "unavailable") {
    await refreshSession();
  }
  const target = destination(route.path);
  if (target && target !== route.path) {
    await navigateTo(target, { replace: true });
  }
}

onMounted(checkStatus);
</script>

<template>
  <UApp>
    <NuxtRouteAnnouncer />
    <main
      v-if="
        status === 'loading' ||
        (status === 'unavailable' &&
          (authStatus === 'unknown' || authStatus === 'loading'))
      "
      class="flex min-h-dvh items-center justify-center px-4 py-8"
    >
      <p>Loading...</p>
    </main>
    <main
      v-else-if="status === 'error' || authStatus === 'error'"
      class="flex min-h-dvh items-center justify-center px-4 py-8"
    >
      <div class="space-y-4 text-center">
        <p>Application not available</p>
        <UButton @click="checkStatus">Retry</UButton>
      </div>
    </main>
    <NuxtPage v-else />
  </UApp>
</template>
