<script setup lang="ts">
import type { NuxtError } from "#app";

defineProps<{ error: NuxtError }>();

useHead({ title: "Collect Play Achieve" });
</script>

<template>
  <UApp>
    <main class="flex min-h-dvh items-center justify-center px-4 py-8">
      <div class="space-y-4 text-center">
        <h1 class="text-2xl font-semibold">{{ error.statusCode }}</h1>
        <p>{{ error.statusMessage || "Application not available" }}</p>
        <UButton @click="clearError({ redirect: '/' })">Go back home</UButton>
      </div>
    </main>
  </UApp>
</template>
