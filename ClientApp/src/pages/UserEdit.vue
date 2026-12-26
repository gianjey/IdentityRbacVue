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
const model = reactive({ email: '', name: '', surName: '', password: '', confirmPassword: '' });
// Id dei gruppi spuntati
const selected = ref<number[]>([]);
const { item: allGroups } = useItem(api.allGroups);
const { item, missing } = useItem(id === null ? null : () => api.users.get(id), (user) => {
  model.email = user.email;
  model.name = user.name ?? '';
  model.surName = user.surName ?? '';
  selected.value = user.groups.map((group) => group.id);
});

const { errors, busy, submit } = useSubmit(async () => {
  const groupIds = selected.value;
  await (id === null
    ? api.users.create({ ...model, groupIds })
    : api.users.update(id, { email: model.email, name: model.name, surName: model.surName, groupIds }));
  await router.push('/users');
});
</script>

<template>
  <NotFound v-if="missing" />
  <template v-else>
    <h1>{{ id === null ? 'Create.' : 'Edit.' }}</h1>
    <h2 class="h5">{{ id === null ? 'Create a new account.' : 'User' }}</h2>
    <hr />
    <div v-if="allGroups && (id === null || item)" class="row">
      <div class="col-md-6">
        <ErrorList :errors="errors" />
        <form @submit.prevent="submit">
          <FormField id="Email" v-model="model.email" label="Email" type="email" autocomplete="off" required />
          <FormField id="Name" v-model="model.name" label="Name" />
          <FormField id="SurName" v-model="model.surName" label="SurName" />
          <template v-if="id === null">
            <FormField id="Password" v-model="model.password" label="Password" type="password" autocomplete="new-password" required />
            <FormField id="ConfirmPassword" v-model="model.confirmPassword" label="Confirm password" type="password" autocomplete="new-password" required />
          </template>
          <CheckList
            v-model="selected"
            :legend="id === null ? 'Select User Groups' : 'This User belongs to the following Groups'"
            prefix="group"
            :options="allGroups.map((group) => ({ key: group.id, label: group.name }))"
          />
          <button type="submit" class="btn btn-primary" :disabled="busy">{{ id === null ? 'Create' : 'Save' }}</button>
        </form>
      </div>
    </div>
    <p class="mt-3"><RouterLink class="btn btn-outline-secondary" to="/users">Back to List</RouterLink></p>
  </template>
</template>
