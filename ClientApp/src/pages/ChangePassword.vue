<script setup lang="ts">
import { reactive } from 'vue';
import { RouterLink, useRouter } from 'vue-router';
import { api } from '../core/api';
import { auth } from '../core/auth';
import { useSubmit } from '../core/composables';
import ErrorList from '../shared/ErrorList.vue';
import FormField from '../shared/FormField.vue';

const router = useRouter();
const model = reactive({ oldPassword: '', newPassword: '', confirmPassword: '' });

const { errors, busy, submit } = useSubmit(async () => {
  await api.changePassword({ ...model });
  // Il cookie di accesso e' stato rinnovato: si rilegge anche il token anti-CSRF
  await auth.load();
  await router.push('/manage?changed=1');
});
</script>

<template>
  <h1>Change Password.</h1>
  <div class="row">
    <div class="col-md-6">
      <h2 class="h5">Change Password Form</h2>
      <hr />
      <ErrorList :errors="errors" />
      <form @submit.prevent="submit">
        <FormField id="OldPassword" v-model="model.oldPassword" label="Current password" type="password" autocomplete="current-password" required />
        <FormField id="NewPassword" v-model="model.newPassword" label="New password" type="password" autocomplete="new-password" required />
        <FormField id="ConfirmPassword" v-model="model.confirmPassword" label="Confirm new password" type="password" autocomplete="new-password" required />
        <button type="submit" class="btn btn-primary" :disabled="busy">Change password</button>
      </form>
      <p class="mt-3"><RouterLink class="btn btn-outline-secondary" to="/manage">Back to your account</RouterLink></p>
    </div>
  </div>
</template>
