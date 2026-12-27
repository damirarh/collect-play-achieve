<script setup lang="ts">
useHead({ title: "Register administrator" });

const form = reactive({ username: "", password: "", confirmation: "" });
const submitting = ref(false);
const errors = reactive<{
  username: string[];
  password: string[];
  confirmation: string;
  general: string;
}>({
  username: [],
  password: [],
  confirmation: "",
  general: "",
});
const { status } = useInitStatus();
const { clear: clearSession } = useAuthSession();
const { execute: registerAdmin, error: registrationError } = useApi(
  "/init/register",
  {
    method: "POST",
    body: computed(() => ({
      username: form.username,
      password: form.password,
    })),
    immediate: false,
    server: false,
    watch: false,
  },
);

async function submit() {
  if (submitting.value) return;
  errors.username = [];
  errors.password = [];
  errors.confirmation = "";
  errors.general = "";

  if (form.password !== form.confirmation) {
    errors.confirmation = "Passwords do not match.";
    return;
  }

  submitting.value = true;
  await registerAdmin();
  if (registrationError.value) {
    const problem = registrationError.value.data;
    if (isValidationProblemDetails(problem)) {
      errors.username = problem.errors?.username ?? [];
      errors.password = problem.errors?.password ?? [];
    }
    errors.general = isProblemDetails(problem) ? (problem.detail ?? "") : "";
    if (!errors.username.length && !errors.password.length && !errors.general) {
      errors.general = "Registration failed. Please try again.";
    }
    submitting.value = false;
    return;
  }

  clearSession();
  status.value = "unavailable";
  try {
    await navigateTo("/login", { replace: true });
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
        <h1 class="text-2xl font-semibold">Register administrator</h1>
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
              autocomplete="new-password"
            />
            <template v-if="errors.password.length" #error>
              <FormFieldErrors :messages="errors.password" />
            </template>
          </UFormField>
          <UFormField
            label="Confirm password"
            name="confirmation"
            :error="errors.confirmation"
          >
            <UInput
              v-model="form.confirmation"
              class="w-full"
              type="password"
              autocomplete="new-password"
            />
          </UFormField>
          <p v-if="errors.general" role="alert">{{ errors.general }}</p>
          <UButton type="submit" :loading="submitting"> Register </UButton>
        </form>
      </UPageCard>
    </div>
  </main>
</template>
