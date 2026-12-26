<script setup lang="ts">
import { RouterLink } from 'vue-router';
</script>

<template>
  <h1 class="text-danger">404</h1>
  <p class="lead">The page or the item you asked for does not exist.</p>
  <p><RouterLink to="/">Back to Home</RouterLink></p>
</template>
