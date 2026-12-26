<script setup lang="ts">
// In sviluppo, senza posta configurata, il server restituisce il link che avrebbe inviato per email.
defineProps<{ link: string | null; text: string }>();
</script>

<template>
  <p v-if="link" class="alert alert-warning">
    DEMO: no mail server is configured, so the link is shown here instead of being sent: <a :href="link">{{ text }}</a>
  </p>
</template>
