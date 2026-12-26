<script setup lang="ts">
// Numeri di pagina sotto un elenco.
import type { Paged } from '../core/models';

defineProps<{ data: Paged<unknown> | null }>();
const emit = defineEmits<{ go: [page: number] }>();
</script>

<template>
  <template v-if="data">
    <p class="text-secondary">Page {{ data.page }} of {{ data.pageCount }}</p>
    <nav v-if="data.pageCount > 1" aria-label="Pages">
      <ul class="pagination">
        <li class="page-item" :class="{ disabled: data.page <= 1 }">
          <button type="button" class="page-link" :disabled="data.page <= 1" @click="emit('go', data.page - 1)">&laquo;</button>
        </li>
        <li v-for="n in data.pageCount" :key="n" class="page-item" :class="{ active: n === data.page }">
          <button type="button" class="page-link" @click="emit('go', n)">{{ n }}</button>
        </li>
        <li class="page-item" :class="{ disabled: data.page >= data.pageCount }">
          <button type="button" class="page-link" :disabled="data.page >= data.pageCount" @click="emit('go', data.page + 1)">&raquo;</button>
        </li>
      </ul>
    </nav>
  </template>
</template>
