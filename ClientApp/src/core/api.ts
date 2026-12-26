import type { Articolo, Group, GroupDetails, LinkResponse, ListQuery, Me, NamedItem, Paged, Role, RoleDetails, User, UserDetails } from './models';

// Errore restituito da una chiamata alle API, con i messaggi da mostrare all'utente.
export class ApiError extends Error {
  readonly status: number;
  readonly errors: string[];

  constructor(status: number, errors: string[]) {
    super(errors[0] ?? 'An error has occurred.');
    this.status = status;
    this.errors = errors;
  }
}

// Chiamato quando il server risponde 401 o 403 a una chiamata che non riguarda l'account
// (sessione scaduta, privilegio appena tolto): l'applicazione porta l'utente al login o alla pagina 403.
let onAccessDenied: (status: 401 | 403) => void = () => {};

export function setAccessDeniedHandler(handler: (status: 401 | 403) => void): void {
  onAccessDenied = handler;
}

// Il server consegna il token anti-CSRF nel cookie XSRF-TOKEN: va rimandato nell'intestazione
// X-XSRF-TOKEN di ogni chiamata che modifica qualcosa.
function xsrfToken(): string | null {
  const match = document.cookie.match(/(?:^|;\s*)XSRF-TOKEN=([^;]*)/);
  return match ? decodeURIComponent(match[1]) : null;
}

function defaultMessage(status: number): string {
  switch (status) {
    case 401:
      return 'You must log in.';
    case 403:
      return 'You do not have the privilege required for this operation.';
    case 404:
      return 'The item you asked for does not exist.';
    default:
      return 'An error has occurred.';
  }
}

export async function request<T>(method: string, url: string, body?: unknown): Promise<T> {
  const headers: Record<string, string> = { Accept: 'application/json' };
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json';
  }
  if (method !== 'GET') {
    const token = xsrfToken();
    if (token) {
      headers['X-XSRF-TOKEN'] = token;
    }
  }

  let response: Response;
  try {
    // Il cookie di accesso parte da solo: client e API sono lo stesso sito
    response = await fetch(url, {
      method,
      headers,
      credentials: 'same-origin',
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new ApiError(0, ['The server cannot be reached.']);
  }

  if (!response.ok) {
    let errors: string[] = [];
    try {
      const data: unknown = await response.json();
      const list = (data as { errors?: unknown } | null)?.errors;
      if (Array.isArray(list)) {
        errors = list.map(String);
      }
    } catch {
      // risposta senza corpo JSON
    }
    if ((response.status === 401 || response.status === 403) && !url.startsWith('/api/account/')) {
      onAccessDenied(response.status);
    }
    throw new ApiError(response.status, errors.length > 0 ? errors : [defaultMessage(response.status)]);
  }

  if (response.status === 204) {
    return undefined as T;
  }
  return (await response.json()) as T;
}

function queryString(query: ListQuery): string {
  return new URLSearchParams({ sort: query.sort, search: query.search, page: String(query.page) }).toString();
}

// Le cinque operazioni comuni a privilegi, gruppi, utenti e articoli.
function crud<TRow, TDetails>(base: string) {
  return {
    list: (query: ListQuery) => request<Paged<TRow>>('GET', `${base}?${queryString(query)}`),
    get: (id: number) => request<TDetails>('GET', `${base}/${id}`),
    create: (body: unknown) => request<TDetails>('POST', base, body),
    update: (id: number, body: unknown) => request<TDetails>('PUT', `${base}/${id}`, body),
    remove: (id: number) => request<void>('DELETE', `${base}/${id}`),
  };
}

export const api = {
  roles: crud<Role, RoleDetails>('/api/roles'),
  groups: crud<Group, GroupDetails>('/api/groups'),
  users: crud<User, UserDetails>('/api/users'),
  articoli: crud<Articolo, Articolo>('/api/articoli'),

  allRoles: () => request<Role[]>('GET', '/api/roles/all'),
  allGroups: () => request<NamedItem[]>('GET', '/api/groups/all'),

  me: () => request<Me>('GET', '/api/account/me'),
  login: (email: string, password: string, rememberMe: boolean) =>
    request<void>('POST', '/api/account/login', { email, password, rememberMe }),
  logout: () => request<void>('POST', '/api/account/logout', {}),
  register: (body: unknown) => request<LinkResponse>('POST', '/api/account/register', body),
  confirmEmail: (userId: number, code: string) => request<void>('POST', '/api/account/confirm-email', { userId, code }),
  forgotPassword: (email: string) => request<LinkResponse>('POST', '/api/account/forgot-password', { email }),
  resetPassword: (body: unknown) => request<void>('POST', '/api/account/reset-password', body),
  changePassword: (body: unknown) => request<void>('POST', '/api/account/change-password', body),
};

// I messaggi da mostrare all'utente quando una chiamata fallisce.
export function apiErrors(error: unknown): string[] {
  return error instanceof ApiError ? error.errors : ['An error has occurred.'];
}

// Un clic sull'intestazione ordina per quella colonna, un secondo clic inverte l'ordine.
export function nextSort(current: string, column: string): string {
  return current === column ? column + '_desc' : column;
}

// Vero se tra i privilegi dell'utente c'e' almeno uno di quelli indicati.
export function hasAnyRole(mine: readonly string[], wanted: readonly string[]): boolean {
  return wanted.some((role) => mine.includes(role));
}

// Dopo l'accesso si torna alla pagina richiesta, solo se e' un indirizzo di questo sito.
export function safeReturnUrl(returnUrl: string | null | undefined): string {
  return returnUrl && returnUrl.startsWith('/') && !returnUrl.startsWith('//') && !returnUrl.startsWith('/\\') ? returnUrl : '/';
}
