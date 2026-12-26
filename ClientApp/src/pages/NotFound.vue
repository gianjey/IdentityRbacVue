<script setup lang="ts">
import { RouterLink } from 'vue-router';
</script>

<template>
  <h1 class="text-danger">404</h1>
  <p class="lead">The page or the item you asked for does not exist.</p>
  <p><RouterLink class="btn btn-outline-secondary" to="/">Back to Home</RouterLink></p>
</template>
