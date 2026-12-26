<script setup lang="ts">
// Profilo dell'utente collegato: i suoi gruppi e i privilegi che ne derivano.
import { RouterLink } from 'vue-router';
import { auth } from '../core/auth';
import { useQueryText } from '../core/composables';

const changed = useQueryText('changed') !== null;
</script>

<template>
  <h1>Manage.</h1>
  <p v-if="changed" class="alert alert-success">Your password has been changed.</p>
  <h2 class="h5">Your account</h2>
  <hr />
  <dl class="row">
    <dt class="col-sm-3">Email</dt>
    <dd class="col-sm-9">{{ auth.me.email }}</dd>
    <dt class="col-sm-3">Name</dt>
    <dd class="col-sm-9">{{ auth.me.name }} {{ auth.me.surName }}</dd>
    <dt class="col-sm-3">Password</dt>
    <dd class="col-sm-9"><RouterLink to="/manage/change-password">Change your password</RouterLink></dd>
    <dt class="col-sm-3">Groups</dt>
    <dd class="col-sm-9">
      <span v-if="auth.me.groups.length === 0" class="text-secondary">None</span>
      <span v-for="group in auth.me.groups" :key="group" class="badge text-bg-primary me-1">{{ group }}</span>
    </dd>
    <dt class="col-sm-3">Privileges</dt>
    <dd class="col-sm-9">
      <span v-if="auth.me.roles.length === 0" class="text-secondary">None</span>
      <span v-for="role in auth.me.roles" :key="role" class="badge text-bg-secondary me-1">{{ role }}</span>
    </dd>
  </dl>
</template>
