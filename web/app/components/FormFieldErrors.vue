<script setup lang="ts">
defineProps<{ messages: string[] }>();
</script>

<template>
  <div v-for="(message, index) in messages" :key="index">{{ message }}</div>
</template>
