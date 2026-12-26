<script setup lang="ts">
// Dettaglio di un utente; con "confirmDelete" chiede conferma e lo cancella.
import { RouterLink, useRouter } from 'vue-router';
import { api } from '../core/api';
import { useItem, useRouteId, useSubmit } from '../core/composables';
import ErrorList from '../shared/ErrorList.vue';
import NotFound from './NotFound.vue';

defineProps<{ confirmDelete?: boolean }>();

const id = useRouteId() ?? 0;
const router = useRouter();
const { item: user, missing } = useItem(() => api.users.get(id));

const { errors, busy, submit: remove } = useSubmit(async () => {
  await api.users.remove(id);
  await router.push('/users');
});
</script>

<template>
  <NotFound v-if="missing" />
  <template v-else>
    <h1>{{ confirmDelete ? 'Delete.' : 'Details.' }}</h1>
    <h2 class="h5">{{ confirmDelete ? 'Are you sure you want to delete this User?' : 'User' }}</h2>
    <hr />
    <ErrorList :errors="errors" />
    <template v-if="user">
      <dl class="row">
        <dt class="col-sm-3">UserName</dt>
        <dd class="col-sm-9">{{ user.email }}</dd>
        <dt class="col-sm-3">Name</dt>
        <dd class="col-sm-9">{{ user.name }}</dd>
        <dt class="col-sm-3">SurName</dt>
        <dd class="col-sm-9">{{ user.surName }}</dd>
        <dt class="col-sm-3">Groups</dt>
        <dd class="col-sm-9">
          <span v-if="user.groups.length === 0" class="text-secondary">No Groups found for this user.</span>
          <span v-for="group in user.groups" :key="group.id" class="badge text-bg-primary me-1">{{ group.name }}</span>
        </dd>
      </dl>
      <button v-if="confirmDelete" type="button" class="btn btn-danger me-1" :disabled="busy" @click="remove">Delete</button>
      <template v-else>
        <RouterLink class="btn btn-primary me-1" :to="`/users/${user.id}/edit`">Edit</RouterLink>
        <RouterLink class="btn btn-outline-secondary me-1" :to="{ path: '/account/forgot-password', query: { email: user.email } }">Reset password</RouterLink>
      </template>
      <RouterLink class="btn btn-outline-secondary" to="/users">Back to List</RouterLink>
    </template>
  </template>
</template>
