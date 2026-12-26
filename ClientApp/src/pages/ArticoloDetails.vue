<script setup lang="ts">
// Dettaglio di un articolo; con "confirmDelete" chiede conferma e lo cancella.
import { RouterLink, useRouter } from 'vue-router';
import { api } from '../core/api';
import { auth } from '../core/auth';
import { useItem, useRouteId, useSubmit } from '../core/composables';
import ErrorList from '../shared/ErrorList.vue';
import NotFound from './NotFound.vue';

defineProps<{ confirmDelete?: boolean }>();

const id = useRouteId() ?? 0;
const router = useRouter();
const { item: articolo, missing } = useItem(() => api.articoli.get(id));

const { errors, busy, submit: remove } = useSubmit(async () => {
  await api.articoli.remove(id);
  await router.push('/articoli');
});
</script>

<template>
  <NotFound v-if="missing" />
  <template v-else>
    <h1>{{ confirmDelete ? 'Delete.' : 'Details.' }}</h1>
    <h2 class="h5">{{ confirmDelete ? 'Are you sure you want to delete this?' : 'Articolo' }}</h2>
    <hr />
    <ErrorList :errors="errors" />
    <template v-if="articolo">
      <dl class="row">
        <dt class="col-sm-3">Titolo</dt>
        <dd class="col-sm-9">{{ articolo.titolo }}</dd>
        <dt class="col-sm-3">Testo</dt>
        <dd class="col-sm-9">{{ articolo.testo }}</dd>
      </dl>
      <template v-if="confirmDelete">
        <button type="button" class="btn btn-danger me-1" :disabled="busy" @click="remove">Delete</button>
      </template>
      <template v-else-if="auth.hasAny('Articolo_Edit')"><RouterLink class="btn btn-primary me-1" :to="`/articoli/${articolo.id}/edit`">Edit</RouterLink> </template>
      <RouterLink class="btn btn-outline-secondary" to="/articoli">Back to List</RouterLink>
    </template>
  </template>
</template>
