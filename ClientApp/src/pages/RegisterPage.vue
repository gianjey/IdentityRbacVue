<script setup lang="ts">
import { reactive, ref } from 'vue';
import { api } from '../core/api';
import { useSubmit } from '../core/composables';
import DemoLink from '../shared/DemoLink.vue';
import ErrorList from '../shared/ErrorList.vue';
import FormField from '../shared/FormField.vue';

const model = reactive({ email: '', name: '', surName: '', password: '', confirmPassword: '' });
const done = ref(false);
const link = ref<string | null>(null);

const { errors, busy, submit } = useSubmit(async () => {
  link.value = (await api.register({ ...model })).link;
  done.value = true;
});
</script>

<template>
  <template v-if="done">
    <h1>Check your email.</h1>
    <p class="lead">Please check your email and confirm your account: you must be confirmed before you can reset your password.</p>
    <DemoLink :link="link" text="confirm the account" />
  </template>
  <template v-else>
    <h1>Register.</h1>
    <div class="row">
      <div class="col-md-6">
        <h2 class="h5">Create a new account.</h2>
        <hr />
        <ErrorList :errors="errors" />
        <form @submit.prevent="submit">
          <FormField id="Email" v-model="model.email" label="Email" type="email" autocomplete="username" required />
          <FormField id="Name" v-model="model.name" label="Name" />
          <FormField id="SurName" v-model="model.surName" label="SurName" />
          <FormField id="Password" v-model="model.password" label="Password" type="password" autocomplete="new-password" required />
          <FormField id="ConfirmPassword" v-model="model.confirmPassword" label="Confirm password" type="password" autocomplete="new-password" required />
          <button type="submit" class="btn btn-primary" :disabled="busy">Register</button>
        </form>
      </div>
    </div>
  </template>
</template>
