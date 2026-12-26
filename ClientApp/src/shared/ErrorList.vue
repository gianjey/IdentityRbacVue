<script setup lang="ts">
// Elenco dei messaggi di errore sopra un form.
defineProps<{ errors: string[] }>();
</script>

<template>
  <div v-if="errors.length > 0" class="alert alert-danger validation-summary-errors" role="alert">
    <ul class="mb-0">
      <li v-for="(error, index) in errors" :key="index">{{ error }}</li>
    </ul>
  </div>
</template>
