<script setup lang="ts">
// Campo di testo di un form con la sua etichetta.
defineProps<{ id: string; label: string; type?: string; required?: boolean; autocomplete?: string; maxlength?: number }>();
const model = defineModel<string>({ required: true });
</script>

<template>
  <div class="mb-3">
    <label class="form-label" :for="id">{{ label }}</label>
    <input
      :id="id"
      v-model="model"
      class="form-control"
      :name="id"
      :type="type ?? 'text'"
      :required="required"
      :autocomplete="autocomplete"
      :maxlength="maxlength"
    />
  </div>
</template>
