import { createApp } from 'vue';
import 'bootstrap/dist/css/bootstrap.min.css';
import './styles.css';
import App from './App.vue';
import { auth } from './core/auth';
import { router } from './router';

// Prima di mostrare qualcosa si aspetta di sapere chi e' l'utente collegato
void auth.load().then(() => createApp(App).use(router).mount('#app'));
