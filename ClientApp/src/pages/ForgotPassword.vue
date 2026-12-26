<script setup lang="ts">
import { ref } from 'vue';
import { api } from '../core/api';
import { useQueryText, useSubmit } from '../core/composables';
import DemoLink from '../shared/DemoLink.vue';
import ErrorList from '../shared/ErrorList.vue';
import FormField from '../shared/FormField.vue';

// L'amministratore arriva qui dalla pagina di un utente, con l'email gia' compilata
const email = ref(useQueryText('email') ?? '');
const done = ref(false);
const link = ref<string | null>(null);

const { errors, busy, submit } = useSubmit(async () => {
  link.value = (await api.forgotPassword(email.value)).link;
  done.value = true;
});
</script>

<template>
  <template v-if="done">
    <h1>Forgot Password Confirmation.</h1>
    <p class="lead">Please check your email to reset your password.</p>
    <DemoLink :link="link" text="reset the password" />
  </template>
  <template v-else>
    <h1>Forgot your password?</h1>
    <div class="row">
      <div class="col-md-6">
        <h2 class="h5">Enter your email.</h2>
        <hr />
        <ErrorList :errors="errors" />
        <form @submit.prevent="submit">
          <FormField id="Email" v-model="email" label="Email" type="email" required />
          <button type="submit" class="btn btn-primary" :disabled="busy">Email Link</button>
        </form>
      </div>
    </div>
  </template>
</template>
