<script setup lang="ts">
// Intestazione di colonna su cui si puo' ordinare.
defineProps<{ column: string }>();
const emit = defineEmits<{ sort: [column: string] }>();
</script>

<template>
  <th>
    <button type="button" class="btn btn-link p-0 fw-bold" @click="emit('sort', column)"><slot /></button>
  </th>
</template>
