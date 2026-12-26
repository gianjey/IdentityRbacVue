<script setup lang="ts">
// Esempio di pagine protette: ogni comando compare solo a chi ha il privilegio corrispondente.
import { RouterLink } from 'vue-router';
import { api } from '../core/api';
import { auth } from '../core/auth';
import { useList } from '../core/composables';
import type { Articolo } from '../core/models';
import ErrorList from '../shared/ErrorList.vue';
import PagerNav from '../shared/PagerNav.vue';
import SearchBox from '../shared/SearchBox.vue';
import SortHeader from '../shared/SortHeader.vue';

const { data, errors, toggleSort, find, go } = useList<Articolo>(api.articoli.list);
</script>

<template>
  <h1>Articoli</h1>
  <p v-if="auth.hasAny('Articolo_Create')"><RouterLink class="btn btn-primary" to="/articoli/new">Create New</RouterLink></p>
  <SearchBox @find="find" />
  <ErrorList :errors="errors" />
  <table class="table table-striped align-middle">
    <thead>
      <tr>
        <SortHeader column="id" @sort="toggleSort">Id</SortHeader>
        <SortHeader column="titolo" @sort="toggleSort">Titolo</SortHeader>
        <th>Testo</th>
        <th></th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="articolo in data?.items" :key="articolo.id">
        <td>{{ articolo.id }}</td>
        <td>{{ articolo.titolo }}</td>
        <td>{{ articolo.testo }}</td>
        <td class="elenco-azioni">
          <template v-if="auth.hasAny('Articolo_Edit')"><RouterLink class="btn btn-sm btn-outline-primary ms-1" :to="`/articoli/${articolo.id}/edit`">Edit</RouterLink> </template>
          <RouterLink class="btn btn-sm btn-outline-secondary ms-1" :to="`/articoli/${articolo.id}`">Details</RouterLink>
          <template v-if="auth.hasAny('Articolo_Delete')"><RouterLink class="btn btn-sm btn-outline-danger ms-1" :to="`/articoli/${articolo.id}/delete`">Delete</RouterLink></template>
        </td>
      </tr>
    </tbody>
  </table>
  <PagerNav :data="data" @go="go" />
</template>
