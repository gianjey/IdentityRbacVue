<script setup lang="ts">
// Dettaglio di un gruppo; con "confirmDelete" chiede conferma e lo cancella.
import { RouterLink, useRouter } from 'vue-router';
import { api } from '../core/api';
import { useItem, useRouteId, useSubmit } from '../core/composables';
import ErrorList from '../shared/ErrorList.vue';
import NotFound from './NotFound.vue';

defineProps<{ confirmDelete?: boolean }>();

const id = useRouteId() ?? 0;
const router = useRouter();
const { item: group, missing } = useItem(() => api.groups.get(id));

const { errors, busy, submit: remove } = useSubmit(async () => {
  await api.groups.remove(id);
  await router.push('/groups');
});
</script>

<template>
  <NotFound v-if="missing" />
  <template v-else>
    <h1>{{ confirmDelete ? 'Delete.' : 'Details.' }}</h1>
    <template v-if="confirmDelete">
      <h2 class="h5">Are you sure you want to delete this Group?</h2>
      <p>The users of this group will lose the privileges it grants.</p>
    </template>
    <h2 v-else class="h5">ApplicationGroup</h2>
    <hr />
    <ErrorList :errors="errors" />
    <template v-if="group">
      <dl class="row">
        <dt class="col-sm-3">Name</dt>
        <dd class="col-sm-9">{{ group.name }}</dd>
        <dt class="col-sm-3">Description</dt>
        <dd class="col-sm-9">{{ group.description }}</dd>
        <dt class="col-sm-3">Permissions</dt>
        <dd class="col-sm-9">
          <span v-if="group.roles.length === 0" class="text-secondary">No permissions in this group.</span>
          <span v-for="role in group.roles" :key="role" class="badge text-bg-secondary me-1">{{ role }}</span>
        </dd>
        <dt class="col-sm-3">Users</dt>
        <dd class="col-sm-9">
          <span v-if="group.users.length === 0" class="text-secondary">No users in this group.</span>
          <div v-for="user in group.users" :key="user.id">{{ user.email }}</div>
        </dd>
      </dl>
      <button v-if="confirmDelete" type="button" class="btn btn-danger me-1" :disabled="busy" @click="remove">Delete</button>
      <RouterLink class="btn btn-primary me-1" v-else :to="`/groups/${group.id}/edit`">Edit</RouterLink>
      <RouterLink class="btn btn-outline-secondary" to="/groups">Back to List</RouterLink>
    </template>
  </template>
</template>
