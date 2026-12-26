<script setup lang="ts">
import { RouterLink } from 'vue-router';
</script>

<template>
  <h1 class="text-danger">403</h1>
  <p class="lead">You do not have the privilege required to open this page.</p>
  <p><RouterLink class="btn btn-outline-secondary" to="/">Back to Home</RouterLink></p>
</template>
