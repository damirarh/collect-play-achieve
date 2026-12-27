<script setup lang="ts">
useHead({ title: "Login" });

const form = reactive({ username: "", password: "" });
const errors = reactive<{
  username: string[];
  password: string[];
  general: string;
}>({
  username: [],
  password: [],
  general: "",
});
const submitting = ref(false);
const { refresh: refreshSession, status: authStatus } = useAuthSession();
const { execute: login, error: loginError } = useApi("/auth/login", {
  method: "POST",
  body: computed(() => ({ username: form.username, password: form.password })),
  immediate: false,
  server: false,
  watch: false,
  retry: 0,
});

async function submit() {
  if (submitting.value) return;
  errors.username = [];
  errors.password = [];
  errors.general = "";
  submitting.value = true;
  try {
    await login();
    if (loginError.value) {
      const problem = loginError.value.data;
      if (isValidationProblemDetails(problem)) {
        errors.username = problem.errors?.username ?? [];
        errors.password = problem.errors?.password ?? [];
      }
      errors.general = isProblemDetails(problem) ? (problem.detail ?? "") : "";
      if (
        !errors.username.length &&
        !errors.password.length &&
        !errors.general
      ) {
        errors.general = "Login failed. Please try again.";
      }
      return;
    }
    await refreshSession();
    if (authStatus.value === "signed-in") {
      await navigateTo("/", { replace: true });
    } else if (authStatus.value === "signed-out") {
      errors.general = "Login failed. Please try again.";
    }
  } finally {
    submitting.value = false;
  }
}
</script>

<template>
  <main class="flex min-h-dvh items-center justify-center px-4 py-8">
    <div class="w-full max-w-md space-y-6">
      <AppBrand />
      <UPageCard class="w-full">
        <h1 class="text-2xl font-semibold">Login</h1>
        <form class="w-full space-y-4" @submit.prevent="submit">
          <UFormField
            label="Username"
            name="username"
            :error="!!errors.username.length"
          >
            <UInput
              v-model="form.username"
              class="w-full"
              autocomplete="username"
            />
            <template v-if="errors.username.length" #error>
              <FormFieldErrors :messages="errors.username" />
            </template>
          </UFormField>
          <UFormField
            label="Password"
            name="password"
            :error="!!errors.password.length"
          >
            <UInput
              v-model="form.password"
              class="w-full"
              type="password"
              autocomplete="current-password"
            />
            <template v-if="errors.password.length" #error>
              <FormFieldErrors :messages="errors.password" />
            </template>
          </UFormField>
          <p v-if="errors.general" role="alert">{{ errors.general }}</p>
          <UButton type="submit" :loading="submitting">Login</UButton>
        </form>
      </UPageCard>
    </div>
  </main>
</template>
