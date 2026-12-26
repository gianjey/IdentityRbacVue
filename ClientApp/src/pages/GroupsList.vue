<script setup lang="ts">
// Gestione dei gruppi (i ruoli) e dei privilegi che concedono.
import { RouterLink } from 'vue-router';
import { api } from '../core/api';
import { useList } from '../core/composables';
import type { Group } from '../core/models';
import ErrorList from '../shared/ErrorList.vue';
import PagerNav from '../shared/PagerNav.vue';
import SearchBox from '../shared/SearchBox.vue';
import SortHeader from '../shared/SortHeader.vue';

const { data, errors, toggleSort, find, go } = useList<Group>(api.groups.list);
</script>

<template>
  <h1>Groups</h1>
  <p><RouterLink class="btn btn-primary" to="/groups/new">Create New</RouterLink></p>
  <SearchBox @find="find" />
  <ErrorList :errors="errors" />
  <table class="table table-striped align-middle">
    <thead>
      <tr>
        <SortHeader column="id" @sort="toggleSort">Id</SortHeader>
        <SortHeader column="name" @sort="toggleSort">Name</SortHeader>
        <SortHeader column="description" @sort="toggleSort">Description</SortHeader>
        <th></th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="group in data?.items" :key="group.id">
        <td>{{ group.id }}</td>
        <td>{{ group.name }}</td>
        <td>{{ group.description }}</td>
        <td class="elenco-azioni">
          <RouterLink class="btn btn-sm btn-outline-primary ms-1" :to="`/groups/${group.id}/edit`">Edit</RouterLink> <RouterLink class="btn btn-sm btn-outline-secondary ms-1" :to="`/groups/${group.id}`">Details</RouterLink>
          <RouterLink class="btn btn-sm btn-outline-danger ms-1" :to="`/groups/${group.id}/delete`">Delete</RouterLink>
        </td>
      </tr>
    </tbody>
  </table>
  <PagerNav :data="data" @go="go" />
</template>
