<script setup lang="ts">
import { reactive } from 'vue';
import { RouterLink, useRouter } from 'vue-router';
import { api } from '../core/api';
import { useItem, useRouteId, useSubmit } from '../core/composables';
import ErrorList from '../shared/ErrorList.vue';
import FormField from '../shared/FormField.vue';
import NotFound from './NotFound.vue';

const id = useRouteId();
const router = useRouter();
const model = reactive({ titolo: '', testo: '' });
const { item, missing } = useItem(id === null ? null : () => api.articoli.get(id), (articolo) => {
  model.titolo = articolo.titolo;
  model.testo = articolo.testo;
});

const { errors, busy, submit } = useSubmit(async () => {
  await (id === null ? api.articoli.create({ ...model }) : api.articoli.update(id, { ...model }));
  await router.push('/articoli');
});
</script>

<template>
  <NotFound v-if="missing" />
  <template v-else>
    <h1>{{ id === null ? 'Create.' : 'Edit.' }}</h1>
    <h2 class="h5">Articolo</h2>
    <hr />
    <div v-if="id === null || item" class="row">
      <div class="col-md-6">
        <ErrorList :errors="errors" />
        <form @submit.prevent="submit">
          <FormField id="Titolo" v-model="model.titolo" label="Titolo" :maxlength="50" required />
          <div class="mb-3">
            <label class="form-label" for="Testo">Testo</label>
            <textarea id="Testo" v-model="model.testo" class="form-control" name="Testo" rows="4" maxlength="255" required></textarea>
          </div>
          <button type="submit" class="btn btn-primary" :disabled="busy">{{ id === null ? 'Create' : 'Save' }}</button>
        </form>
      </div>
    </div>
    <p class="mt-3"><RouterLink class="btn btn-outline-secondary" to="/articoli">Back to List</RouterLink></p>
  </template>
</template>
