<script setup lang="ts">
import { reactive, ref } from 'vue';
import { RouterLink, useRouter } from 'vue-router';
import { api } from '../core/api';
import { useItem, useRouteId, useSubmit } from '../core/composables';
import CheckList from '../shared/CheckList.vue';
import ErrorList from '../shared/ErrorList.vue';
import FormField from '../shared/FormField.vue';
import NotFound from './NotFound.vue';

const id = useRouteId();
const router = useRouter();
const model = reactive({ name: '', description: '' });
// Nomi dei privilegi spuntati
const selected = ref<string[]>([]);
const { item: allRoles } = useItem(api.allRoles);
const { item, missing } = useItem(id === null ? null : () => api.groups.get(id), (group) => {
  model.name = group.name;
  model.description = group.description ?? '';
  selected.value = [...group.roles];
});

const { errors, busy, submit } = useSubmit(async () => {
  const body = { ...model, roles: selected.value };
  await (id === null ? api.groups.create(body) : api.groups.update(id, body));
  await router.push('/groups');
});
</script>

<template>
  <NotFound v-if="missing" />
  <template v-else>
    <h1>{{ id === null ? 'Create.' : 'Edit.' }}</h1>
    <h2 class="h5">ApplicationGroup</h2>
    <hr />
    <div v-if="allRoles && (id === null || item)" class="row">
      <div class="col-md-6">
        <ErrorList :errors="errors" />
        <form @submit.prevent="submit">
          <FormField id="Name" v-model="model.name" label="Name" required />
          <FormField id="Description" v-model="model.description" label="Description" />
          <CheckList v-model="selected" legend="Permissions" prefix="role" :options="allRoles.map((role) => ({ key: role.name, label: role.name }))" />
          <button type="submit" class="btn btn-primary" :disabled="busy">{{ id === null ? 'Create' : 'Save' }}</button>
        </form>
      </div>
    </div>
    <p class="mt-3"><RouterLink class="btn btn-outline-secondary" to="/groups">Back to List</RouterLink></p>
  </template>
</template>
