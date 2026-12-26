<script setup lang="ts">
import { RouterLink } from 'vue-router';
import { auth } from '../core/auth';
</script>

<template>
  <div class="p-5 mb-4 bg-light rounded-3">
    <h1 class="display-5">IdentityRbacVue</h1>
    <p class="lead">Users, roles and privileges with ASP.NET Core Identity and Vue.</p>
    <p>
      A user belongs to one or more groups (the roles); every group grants a set of privileges; every API endpoint declares the
      privilege it requires.
    </p>
    <RouterLink v-if="auth.me.authenticated" class="btn btn-primary" to="/manage">Your account</RouterLink>
    <RouterLink v-else class="btn btn-primary" to="/account/login">Log in</RouterLink>
  </div>
  <div class="row">
    <div class="col-md-4">
      <h2 class="h4">Privileges</h2>
      <p>Named permissions such as <code>Articolo_Edit</code>, checked by the API with <code>RequireRoles("...")</code>.</p>
    </div>
    <div class="col-md-4">
      <h2 class="h4">Groups</h2>
      <p>A group collects the privileges of a role, for example <em>Users</em> or <em>SuperAdmins</em>.</p>
    </div>
    <div class="col-md-4">
      <h2 class="h4">Users</h2>
      <p>A user gets the privileges of all the groups it belongs to.</p>
    </div>
  </div>
</template>
