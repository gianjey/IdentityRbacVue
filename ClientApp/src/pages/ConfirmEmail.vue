<script setup lang="ts">
import { ref } from 'vue';
import { RouterLink } from 'vue-router';
import { api } from '../core/api';
import { useQueryText } from '../core/composables';

const userId = Number(useQueryText('userId'));
const code = useQueryText('code') ?? '';
const valid = Number.isInteger(userId) && userId > 0 && code !== '';
const state = ref<'wait' | 'ok' | 'error'>(valid ? 'wait' : 'error');

if (valid) {
  api.confirmEmail(userId, code).then(
    () => (state.value = 'ok'),
    () => (state.value = 'error'),
  );
}
</script>

<template>
  <template v-if="state === 'ok'">
    <h1>Confirm Email.</h1>
    <p class="lead">Thank you for confirming your email. Please <RouterLink to="/account/login">click here to log in</RouterLink>.</p>
  </template>
  <template v-else-if="state === 'error'">
    <h1 class="text-danger">Error.</h1>
    <p class="lead">The confirmation link is not valid.</p>
  </template>
</template>
