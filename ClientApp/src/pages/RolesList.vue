<script setup lang="ts">
// Gestione dei privilegi (i "role" di Identity).
import { RouterLink } from 'vue-router';
import { api } from '../core/api';
import { useList } from '../core/composables';
import type { Role } from '../core/models';
import ErrorList from '../shared/ErrorList.vue';
import PagerNav from '../shared/PagerNav.vue';
import SearchBox from '../shared/SearchBox.vue';
import SortHeader from '../shared/SortHeader.vue';

const { data, errors, toggleSort, find, go } = useList<Role>(api.roles.list);
</script>

<template>
  <h1>Roles</h1>
  <p><RouterLink class="btn btn-primary" to="/roles/new">Create New</RouterLink></p>
  <SearchBox @find="find" />
  <ErrorList :errors="errors" />
  <table class="table table-striped align-middle">
    <thead>
      <tr>
        <SortHeader column="id" @sort="toggleSort">Id</SortHeader>
        <SortHeader column="name" @sort="toggleSort">Name</SortHeader>
        <th></th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="role in data?.items" :key="role.id">
        <td>{{ role.id }}</td>
        <td>{{ role.name }}</td>
        <td class="elenco-azioni">
          <RouterLink class="btn btn-sm btn-outline-primary ms-1" :to="`/roles/${role.id}/edit`">Edit</RouterLink> <RouterLink class="btn btn-sm btn-outline-secondary ms-1" :to="`/roles/${role.id}`">Details</RouterLink>
          <RouterLink class="btn btn-sm btn-outline-danger ms-1" :to="`/roles/${role.id}/delete`">Delete</RouterLink>
        </td>
      </tr>
    </tbody>
  </table>
  <PagerNav :data="data" @go="go" />
</template>
