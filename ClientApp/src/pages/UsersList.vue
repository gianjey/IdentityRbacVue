<script setup lang="ts">
// Gestione degli utenti e dei gruppi a cui appartengono.
import { RouterLink } from 'vue-router';
import { api } from '../core/api';
import { useList } from '../core/composables';
import type { User } from '../core/models';
import ErrorList from '../shared/ErrorList.vue';
import PagerNav from '../shared/PagerNav.vue';
import SearchBox from '../shared/SearchBox.vue';
import SortHeader from '../shared/SortHeader.vue';

const { data, errors, toggleSort, find, go } = useList<User>(api.users.list);
</script>

<template>
  <h1>Users</h1>
  <p><RouterLink class="btn btn-primary" to="/users/new">Create New</RouterLink></p>
  <SearchBox @find="find" />
  <ErrorList :errors="errors" />
  <table class="table table-striped align-middle">
    <thead>
      <tr>
        <SortHeader column="id" @sort="toggleSort">Id</SortHeader>
        <SortHeader column="email" @sort="toggleSort">UserName</SortHeader>
        <SortHeader column="name" @sort="toggleSort">Name</SortHeader>
        <SortHeader column="surname" @sort="toggleSort">SurName</SortHeader>
        <th></th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="user in data?.items" :key="user.id">
        <td>{{ user.id }}</td>
        <td>{{ user.email }}</td>
        <td>{{ user.name }}</td>
        <td>{{ user.surName }}</td>
        <td class="elenco-azioni">
          <RouterLink class="btn btn-sm btn-outline-primary ms-1" :to="`/users/${user.id}/edit`">Edit</RouterLink> <RouterLink class="btn btn-sm btn-outline-secondary ms-1" :to="`/users/${user.id}`">Details</RouterLink>
          <RouterLink class="btn btn-sm btn-outline-danger ms-1" :to="`/users/${user.id}/delete`">Delete</RouterLink>
        </td>
      </tr>
    </tbody>
  </table>
  <PagerNav :data="data" @go="go" />
</template>
