import { reactive } from 'vue';
import { api, hasAnyRole } from './api';
import type { Me } from './models';

const ANONYMOUS: Me = { authenticated: false, id: 0, email: '', name: null, surName: null, groups: [], roles: [] };

const state = reactive<{ me: Me }>({ me: ANONYMOUS });

// L'utente collegato e i suoi privilegi. Servono solo a decidere cosa mostrare:
// i controlli veri li fa il server a ogni chiamata.
export const auth = {
  get me(): Me {
    return state.me;
  },

  // Rilegge dal server chi e' l'utente collegato.
  // La stessa chiamata consegna il token anti-CSRF, che cambia con l'utente:
  // per questo va ripetuta dopo l'accesso e dopo l'uscita.
  async load(): Promise<Me> {
    let current = ANONYMOUS;
    try {
      current = await api.me();
    } catch {
      // server non raggiungibile: nessun utente collegato
    }
    state.me = current;
    return current;
  },

  // Vero se l'utente ha almeno uno dei privilegi indicati
  hasAny(...roles: string[]): boolean {
    return hasAnyRole(state.me.roles, roles);
  },

  async login(email: string, password: string, rememberMe: boolean): Promise<void> {
    await api.login(email, password, rememberMe);
    await auth.load();
  },

  async logout(): Promise<void> {
    await api.logout();
    await auth.load();
  },
};
