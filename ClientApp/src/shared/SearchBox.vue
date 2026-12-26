<script setup lang="ts">
// Casella di ricerca degli elenchi.
import { ref } from 'vue';

const emit = defineEmits<{ find: [text: string] }>();
const text = ref('');
</script>

<template>
  <form class="row row-cols-auto g-2 align-items-center my-3" @submit.prevent="emit('find', text)">
    <div class="col">
      <label class="col-form-label" for="search">Find by name:</label>
    </div>
    <div class="col">
      <input id="search" v-model="text" class="form-control" name="search" />
    </div>
    <div class="col">
      <button type="submit" class="btn btn-outline-secondary">Search</button>
    </div>
  </form>
</template>
