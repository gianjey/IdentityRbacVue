import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router';
import { setAccessDeniedHandler } from './core/api';
import { auth } from './core/auth';
import ChangePassword from './pages/ChangePassword.vue';
import ConfirmEmail from './pages/ConfirmEmail.vue';
import ForgotPassword from './pages/ForgotPassword.vue';
import LoginPage from './pages/LoginPage.vue';
import ManagePage from './pages/ManagePage.vue';
import RegisterPage from './pages/RegisterPage.vue';
import ResetPassword from './pages/ResetPassword.vue';
import ArticoliList from './pages/ArticoliList.vue';
import ArticoloDetails from './pages/ArticoloDetails.vue';
import ArticoloEdit from './pages/ArticoloEdit.vue';
import GroupDetails from './pages/GroupDetails.vue';
import GroupEdit from './pages/GroupEdit.vue';
import GroupsList from './pages/GroupsList.vue';
import RoleDetails from './pages/RoleDetails.vue';
import RoleEdit from './pages/RoleEdit.vue';
import RolesList from './pages/RolesList.vue';
import UserDetails from './pages/UserDetails.vue';
import UserEdit from './pages/UserEdit.vue';
import UsersList from './pages/UsersList.vue';
import AboutPage from './pages/AboutPage.vue';
import ContactPage from './pages/ContactPage.vue';
import ForbiddenPage from './pages/ForbiddenPage.vue';
import HomePage from './pages/HomePage.vue';
import NotFound from './pages/NotFound.vue';

declare module 'vue-router' {
  interface RouteMeta {
    title: string;
    // Pagina riservata a chi ha fatto l'accesso
    auth?: boolean;
    // Pagina riservata a chi ha almeno uno di questi privilegi
    roles?: string[];
  }
}

const ADMIN = ['Admin'];
const READ = ['Admin', 'Articolo_Read'];

// Elenco, creazione, dettaglio, modifica e cancellazione di una tabella.
function crud(
  path: string,
  pages: { list: RouteRecordRaw['component']; edit: RouteRecordRaw['component']; details: RouteRecordRaw['component'] },
  roles: { read: string[]; create: string[]; edit: string[]; remove: string[] },
  title: string,
): RouteRecordRaw[] {
  return [
    { path, component: pages.list, meta: { title, roles: roles.read } },
    { path: `${path}/new`, component: pages.edit, meta: { title: 'Create', roles: roles.create } },
    { path: `${path}/:id(\\d+)`, component: pages.details, meta: { title: 'Details', roles: roles.read } },
    { path: `${path}/:id(\\d+)/edit`, component: pages.edit, meta: { title: 'Edit', roles: roles.edit } },
    { path: `${path}/:id(\\d+)/delete`, component: pages.details, props: { confirmDelete: true }, meta: { title: 'Delete', roles: roles.remove } },
  ] as RouteRecordRaw[];
}

const admin = { read: ADMIN, create: ADMIN, edit: ADMIN, remove: ADMIN };

const routes: RouteRecordRaw[] = [
  { path: '/', component: HomePage, meta: { title: 'IdentityRbacVue' } },
  { path: '/about', component: AboutPage, meta: { title: 'About', auth: true } },
  { path: '/contact', component: ContactPage, meta: { title: 'Contact' } },

  { path: '/account/login', component: LoginPage, meta: { title: 'Log in' } },
  { path: '/account/register', component: RegisterPage, meta: { title: 'Register' } },
  { path: '/account/confirm-email', component: ConfirmEmail, meta: { title: 'Confirm Email' } },
  { path: '/account/forgot-password', component: ForgotPassword, meta: { title: 'Forgot your password?' } },
  { path: '/account/reset-password', component: ResetPassword, meta: { title: 'Reset password' } },
  { path: '/manage', component: ManagePage, meta: { title: 'Manage', auth: true } },
  { path: '/manage/change-password', component: ChangePassword, meta: { title: 'Change Password', auth: true } },

  ...crud(
    '/articoli',
    { list: ArticoliList, edit: ArticoloEdit, details: ArticoloDetails },
    { read: READ, create: ['Articolo_Create'], edit: ['Articolo_Edit'], remove: ['Articolo_Delete'] },
    'Articoli',
  ),
  ...crud('/roles', { list: RolesList, edit: RoleEdit, details: RoleDetails }, admin, 'Roles'),
  ...crud('/groups', { list: GroupsList, edit: GroupEdit, details: GroupDetails }, admin, 'Groups'),
  ...crud('/users', { list: UsersList, edit: UserEdit, details: UserDetails }, admin, 'Users'),

  { path: '/forbidden', component: ForbiddenPage, meta: { title: 'Forbidden' } },
  { path: '/:resto(.*)*', component: NotFound, meta: { title: 'Not found' } },
];

export const router = createRouter({ history: createWebHistory(), routes });

// Le protezioni delle rotte evitano di mostrare pagine inutilizzabili;
// i dati restano protetti dal server, che controlla il privilegio a ogni chiamata.
router.beforeEach(async (to) => {
  const roles = to.meta.roles;
  if (!to.meta.auth && !roles) {
    return true;
  }
  // I privilegi possono essere cambiati da un amministratore: si rileggono a ogni cambio di pagina
  const me = await auth.load();
  if (!me.authenticated) {
    return { path: '/account/login', query: { returnUrl: to.fullPath } };
  }
  if (roles && !auth.hasAny(...roles)) {
    return { path: '/forbidden', replace: true };
  }
  return true;
});

router.afterEach((to) => {
  document.title = to.meta.title;
});

// Se il server risponde 401 o 403 a una chiamata (sessione scaduta, privilegio appena tolto)
// l'utente viene portato alla pagina di accesso o a quella di accesso negato.
setAccessDeniedHandler((status) => {
  void auth.load().then(() => {
    if (status === 401) {
      void router.push({ path: '/account/login', query: { returnUrl: router.currentRoute.value.fullPath } });
    } else {
      void router.replace('/forbidden');
    }
  });
});
