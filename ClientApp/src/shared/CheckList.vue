<script setup lang="ts" generic="K extends string | number">
// Elenco di caselle da spuntare (privilegi di un gruppo, gruppi di un utente).
defineProps<{ legend: string; prefix: string; options: { key: K; label: string }[] }>();
// Chiavi delle caselle spuntate
const model = defineModel<K[]>({ required: true });
</script>

<template>
  <fieldset class="mb-3">
    <legend class="form-label fs-6 fw-bold">{{ legend }}</legend>
    <div v-for="option in options" :key="option.key" class="form-check">
      <input :id="prefix + option.key" v-model="model" class="form-check-input" type="checkbox" :value="option.key" />
      <label class="form-check-label" :for="prefix + option.key">{{ option.label }}</label>
    </div>
  </fieldset>
</template>
