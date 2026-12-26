<script setup lang="ts">
import { ref } from 'vue';
import { RouterLink, useRouter } from 'vue-router';
import { api } from '../core/api';
import { useItem, useRouteId, useSubmit } from '../core/composables';
import ErrorList from '../shared/ErrorList.vue';
import FormField from '../shared/FormField.vue';
import NotFound from './NotFound.vue';

const id = useRouteId();
const router = useRouter();
const name = ref('');
const { item, missing } = useItem(id === null ? null : () => api.roles.get(id), (role) => (name.value = role.name));

const { errors, busy, submit } = useSubmit(async () => {
  await (id === null ? api.roles.create({ name: name.value }) : api.roles.update(id, { name: name.value }));
  await router.push('/roles');
});
</script>

<template>
  <NotFound v-if="missing" />
  <template v-else>
    <h1>{{ id === null ? 'Create.' : 'Edit.' }}</h1>
    <h2 class="h5">Role</h2>
    <hr />
    <div v-if="id === null || item" class="row">
      <div class="col-md-6">
        <ErrorList :errors="errors" />
        <form @submit.prevent="submit">
          <FormField id="Name" v-model="name" label="Role name" required />
          <button type="submit" class="btn btn-primary" :disabled="busy">{{ id === null ? 'Create' : 'Save' }}</button>
        </form>
      </div>
    </div>
    <p class="mt-3"><RouterLink class="btn btn-outline-secondary" to="/roles">Back to List</RouterLink></p>
  </template>
</template>
