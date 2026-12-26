<script setup lang="ts">
import { reactive, ref } from 'vue';
import { RouterLink } from 'vue-router';
import { api } from '../core/api';
import { useQueryText, useSubmit } from '../core/composables';
import ErrorList from '../shared/ErrorList.vue';
import FormField from '../shared/FormField.vue';

const code = useQueryText('code') ?? '';
const model = reactive({ email: '', password: '', confirmPassword: '' });
const done = ref(false);

const { errors, busy, submit } = useSubmit(async () => {
  await api.resetPassword({ ...model, code });
  done.value = true;
});
</script>

<template>
  <template v-if="done">
    <h1>Reset password confirmation.</h1>
    <p class="lead">Your password has been reset. Please <RouterLink to="/account/login">click here to log in</RouterLink>.</p>
  </template>
  <template v-else-if="!code">
    <h1 class="text-danger">Error.</h1>
    <p class="lead">The reset link is not valid.</p>
  </template>
  <template v-else>
    <h1>Reset password.</h1>
    <div class="row">
      <div class="col-md-6">
        <h2 class="h5">Reset your password.</h2>
        <hr />
        <ErrorList :errors="errors" />
        <form @submit.prevent="submit">
          <FormField id="Email" v-model="model.email" label="Email" type="email" autocomplete="username" required />
          <FormField id="Password" v-model="model.password" label="Password" type="password" autocomplete="new-password" required />
          <FormField id="ConfirmPassword" v-model="model.confirmPassword" label="Confirm password" type="password" autocomplete="new-password" required />
          <button type="submit" class="btn btn-primary" :disabled="busy">Reset</button>
        </form>
      </div>
    </div>
  </template>
</template>
