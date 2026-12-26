<script setup lang="ts">
// Dettaglio di un privilegio; con "confirmDelete" chiede conferma e lo cancella.
import { RouterLink, useRouter } from 'vue-router';
import { api } from '../core/api';
import { useItem, useRouteId, useSubmit } from '../core/composables';
import ErrorList from '../shared/ErrorList.vue';
import NotFound from './NotFound.vue';

defineProps<{ confirmDelete?: boolean }>();

const id = useRouteId() ?? 0;
const router = useRouter();
const { item: role, missing } = useItem(() => api.roles.get(id));

const { errors, busy, submit: remove } = useSubmit(async () => {
  await api.roles.remove(id);
  await router.push('/roles');
});
</script>

<template>
  <NotFound v-if="missing" />
  <template v-else>
    <h1>{{ confirmDelete ? 'Delete.' : 'Details.' }}</h1>
    <template v-if="confirmDelete">
      <h2 class="h5">Are you sure you want to delete this Role?</h2>
      <p>Deleting this Role will remove it from all the groups and users that have it.</p>
    </template>
    <h2 v-else class="h5">Role</h2>
    <hr />
    <ErrorList :errors="errors" />
    <template v-if="role">
      <dl class="row">
        <dt class="col-sm-3">Name</dt>
        <dd class="col-sm-9">{{ role.name }}</dd>
        <dt class="col-sm-3">Users in this role</dt>
        <dd class="col-sm-9">
          <span v-if="role.users.length === 0" class="text-secondary">No users in this role.</span>
          <div v-for="user in role.users" :key="user.id">{{ user.email }}</div>
        </dd>
      </dl>
      <button v-if="confirmDelete" type="button" class="btn btn-danger me-1" :disabled="busy" @click="remove">Delete</button>
      <RouterLink class="btn btn-primary me-1" v-else :to="`/roles/${role.id}/edit`">Edit</RouterLink>
      <RouterLink class="btn btn-outline-secondary" to="/roles">Back to List</RouterLink>
    </template>
  </template>
</template>
