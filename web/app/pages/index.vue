<script setup lang="ts">
useHead({ title: "Home" });

const { clear: clearSession } = useAuthSession();
const submitting = ref(false);
const error = ref("");
const { execute: logout, error: logoutError } = useApi("/auth/logout", {
  method: "POST",
  immediate: false,
  server: false,
  watch: false,
  retry: 0,
});

async function submit() {
  if (submitting.value) return;
  submitting.value = true;
  error.value = "";
  try {
    await logout();
    if (logoutError.value && logoutError.value.statusCode !== 401) {
      const problem = logoutError.value.data;
      error.value = isProblemDetails(problem)
        ? (problem.detail ?? "Logout failed. Please try again.")
        : "Logout failed. Please try again.";
      return;
    }
    clearSession();
    await navigateTo("/login", { replace: true });
  } finally {
    submitting.value = false;
  }
}
</script>

<template>
  <main>
    <p v-if="error" role="alert">{{ error }}</p>
    <UButton :loading="submitting" @click="submit">Logout</UButton>
  </main>
</template>
