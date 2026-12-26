<script setup lang="ts">
import { ref } from 'vue';
import { RouterLink, RouterView, useRoute, useRouter } from 'vue-router';
import { auth } from './core/auth';

const route = useRoute();
const router = useRouter();
// Menu aperto o chiuso sugli schermi stretti
const menuOpen = ref(false);
const year = new Date().getFullYear();

router.afterEach(() => {
  menuOpen.value = false;
});

// Voce di menu evidenziata: la pagina stessa o una delle sue sottopagine
function active(path: string): boolean {
  return path === '/' ? route.path === '/' : route.path === path || route.path.startsWith(path + '/');
}

async function logOff(): Promise<void> {
  // Prima si lascia la pagina (potrebbe essere protetta), poi si esce
  await router.push('/');
  await auth.logout();
}
</script>

<template>
  <nav class="navbar navbar-expand-lg navbar-dark bg-dark">
    <div class="container">
      <RouterLink class="navbar-brand" to="/">IdentityRbacVue</RouterLink>
      <button class="navbar-toggler" type="button" aria-label="Toggle navigation" :aria-expanded="menuOpen" @click="menuOpen = !menuOpen">
        <span class="navbar-toggler-icon"></span>
      </button>
      <div class="navbar-collapse collapse" :class="{ show: menuOpen }">
        <ul class="navbar-nav me-auto">
          <li class="nav-item"><RouterLink class="nav-link" :class="{ active: active('/') }" to="/">Home</RouterLink></li>
          <li class="nav-item"><RouterLink class="nav-link" :class="{ active: active('/about') }" to="/about">About</RouterLink></li>
          <li class="nav-item"><RouterLink class="nav-link" :class="{ active: active('/contact') }" to="/contact">Contact</RouterLink></li>
          <!-- Le voci compaiono solo a chi ha il privilegio: e' una comodita', il controllo lo fa il server -->
          <li v-if="auth.hasAny('Admin', 'Articolo_Read')" class="nav-item">
            <RouterLink class="nav-link" :class="{ active: active('/articoli') }" to="/articoli">Articolo</RouterLink>
          </li>
          <template v-if="auth.hasAny('Admin')">
            <li class="nav-item"><RouterLink class="nav-link" :class="{ active: active('/roles') }" to="/roles">RolesAdmin</RouterLink></li>
            <li class="nav-item"><RouterLink class="nav-link" :class="{ active: active('/users') }" to="/users">UsersAdmin</RouterLink></li>
            <li class="nav-item"><RouterLink class="nav-link" :class="{ active: active('/groups') }" to="/groups">GroupsAdmin</RouterLink></li>
          </template>
        </ul>
        <ul class="navbar-nav">
          <template v-if="auth.me.authenticated">
            <li class="nav-item">
              <RouterLink class="nav-link" :class="{ active: active('/manage') }" to="/manage">Hello {{ auth.me.email }}!</RouterLink>
            </li>
            <li class="nav-item"><button type="button" class="nav-link btn btn-link" @click="logOff">Log off</button></li>
          </template>
          <template v-else>
            <li class="nav-item">
              <RouterLink class="nav-link" :class="{ active: active('/account/register') }" to="/account/register">Register</RouterLink>
            </li>
            <li class="nav-item">
              <RouterLink class="nav-link" :class="{ active: active('/account/login') }" to="/account/login">Log in</RouterLink>
            </li>
          </template>
        </ul>
      </div>
    </div>
  </nav>

  <main class="container">
    <!-- La chiave fa ripartire la pagina quando cambia l'indirizzo (ad esempio da "new" a "edit") -->
    <RouterView :key="route.fullPath" />
    <hr class="mt-5" />
    <footer class="text-secondary pb-3">&copy; {{ year }} - IdentityRbacVue</footer>
  </main>
</template>
