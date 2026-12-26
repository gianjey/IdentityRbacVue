<script setup lang="ts">
import { reactive } from 'vue';
import { RouterLink, useRouter } from 'vue-router';
import { safeReturnUrl } from '../core/api';
import { auth } from '../core/auth';
import { useQueryText, useSubmit } from '../core/composables';
import ErrorList from '../shared/ErrorList.vue';
import FormField from '../shared/FormField.vue';

const router = useRouter();
const returnUrl = useQueryText('returnUrl');
const model = reactive({ email: '', password: '', rememberMe: false });

const { errors, busy, submit } = useSubmit(async () => {
  await auth.login(model.email, model.password, model.rememberMe);
  await router.replace(safeReturnUrl(returnUrl));
});
</script>

<template>
  <h1>Log in.</h1>
  <div class="row">
    <div class="col-md-6">
      <h2 class="h5">Use a local account to log in.</h2>
      <hr />
      <ErrorList :errors="errors" />
      <form @submit.prevent="submit">
        <FormField id="Email" v-model="model.email" label="Email" type="email" autocomplete="username" required />
        <FormField id="Password" v-model="model.password" label="Password" type="password" autocomplete="current-password" required />
        <div class="form-check mb-3">
          <input id="RememberMe" v-model="model.rememberMe" class="form-check-input" name="RememberMe" type="checkbox" />
          <label class="form-check-label" for="RememberMe">Remember me?</label>
        </div>
        <button type="submit" class="btn btn-primary" :disabled="busy">Log in</button>
      </form>
      <p class="mt-3"><RouterLink to="/account/register">Register as a new user</RouterLink></p>
      <p><RouterLink to="/account/forgot-password">Forgot your password?</RouterLink></p>
    </div>
  </div>
</template>
