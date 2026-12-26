import { reactive, ref, shallowRef } from 'vue';
import { useRoute } from 'vue-router';
import { ApiError, apiErrors, nextSort } from './api';
import type { ListQuery, Paged } from './models';

// Stato di un elenco con ricerca, ordinamento per colonna e paginazione.
// Le righe arrivano dal server gia' filtrate, ordinate e tagliate alla pagina richiesta.
export function useList<T>(loader: (query: ListQuery) => Promise<Paged<T>>) {
  const query = reactive<ListQuery>({ sort: '', search: '', page: 1 });
  const data = shallowRef<Paged<T> | null>(null);
  const errors = ref<string[]>([]);
  // Conta le richieste: vale solo la risposta dell'ultima
  let last = 0;

  async function reload(): Promise<void> {
    const current = ++last;
    try {
      const result = await loader({ ...query });
      if (current === last) {
        data.value = result;
        errors.value = [];
      }
    } catch (error) {
      if (current === last) {
        errors.value = apiErrors(error);
      }
    }
  }

  void reload();

  return {
    data,
    errors,
    toggleSort(column: string): void {
      query.sort = nextSort(query.sort, column);
      void reload();
    },
    find(text: string): void {
      query.search = text.trim();
      query.page = 1;
      void reload();
    },
    go(page: number): void {
      query.page = page;
      void reload();
    },
  };
}

// Numero nell'indirizzo della pagina (/users/12/edit), oppure null per le pagine "new".
export function useRouteId(): number | null {
  const id = useRoute().params.id;
  return typeof id === 'string' ? Number(id) : null;
}

// Parametro dopo il "?" nell'indirizzo della pagina, oppure null.
export function useQueryText(name: string): string | null {
  const value = useRoute().query[name];
  const first = Array.isArray(value) ? value[0] : value;
  return first ?? null;
}

// Carica un elemento dal server. "missing" diventa vero se non esiste: la pagina mostra allora il 404.
export function useItem<T>(loader: (() => Promise<T>) | null, onLoad?: (item: T) => void) {
  const item = shallowRef<T | null>(null);
  const missing = ref(false);

  if (loader !== null) {
    loader().then(
      (result) => {
        item.value = result;
        onLoad?.(result);
      },
      (error: unknown) => {
        if (error instanceof ApiError && (error.status === 404 || error.status === 400)) {
          missing.value = true;
        }
      },
    );
  }

  return { item, missing };
}

// Invio di un form: gli errori restituiti dal server finiscono in "errors".
export function useSubmit(action: () => Promise<unknown>) {
  const errors = ref<string[]>([]);
  const busy = ref(false);

  async function submit(): Promise<void> {
    busy.value = true;
    try {
      await action();
    } catch (error) {
      errors.value = apiErrors(error);
    } finally {
      busy.value = false;
    }
  }

  return { errors, busy, submit };
}
