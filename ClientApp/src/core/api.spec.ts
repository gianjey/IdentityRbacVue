import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError, api, apiErrors, hasAnyRole, nextSort, request, safeReturnUrl, setAccessDeniedHandler } from './api';

function risposta(status: number, body?: unknown): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: body === undefined ? {} : { 'Content-Type': 'application/json' },
  });
}

describe('chiamate alle API', () => {
  const fetchMock = vi.fn();

  beforeEach(() => {
    fetchMock.mockReset();
    vi.stubGlobal('fetch', fetchMock);
    document.cookie = 'XSRF-TOKEN=token-di-prova; path=/';
    setAccessDeniedHandler(() => {});
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    document.cookie = 'XSRF-TOKEN=; path=/; expires=Thu, 01 Jan 1970 00:00:00 GMT';
  });

  it('le letture non portano il token anti-CSRF', async () => {
    fetchMock.mockResolvedValue(risposta(200, { items: [], total: 0, page: 1, pageSize: 5, pageCount: 1 }));

    await api.roles.list({ sort: 'name_desc', search: 'Art', page: 2 });

    const [url, options] = fetchMock.mock.calls[0];
    expect(url).toBe('/api/roles?sort=name_desc&search=Art&page=2');
    expect(options.method).toBe('GET');
    expect(options.headers['X-XSRF-TOKEN']).toBeUndefined();
    expect(options.credentials).toBe('same-origin');
  });

  it('le modifiche rimandano il token del cookie XSRF-TOKEN nell intestazione', async () => {
    fetchMock.mockResolvedValue(risposta(201, { id: 9, name: 'Report_Read' }));

    const creato = await api.roles.create({ name: 'Report_Read' });

    const [url, options] = fetchMock.mock.calls[0];
    expect(url).toBe('/api/roles');
    expect(options.method).toBe('POST');
    expect(options.headers['X-XSRF-TOKEN']).toBe('token-di-prova');
    expect(options.headers['Content-Type']).toBe('application/json');
    expect(JSON.parse(options.body)).toEqual({ name: 'Report_Read' });
    expect(creato).toEqual({ id: 9, name: 'Report_Read' });
  });

  it('una risposta 204 non ha contenuto', async () => {
    fetchMock.mockResolvedValue(risposta(204));
    await expect(api.groups.remove(3)).resolves.toBeUndefined();
    expect(fetchMock.mock.calls[0][0]).toBe('/api/groups/3');
    expect(fetchMock.mock.calls[0][1].method).toBe('DELETE');
  });

  it('un rifiuto del server diventa un errore con i suoi messaggi', async () => {
    fetchMock.mockResolvedValue(risposta(400, { errors: ['Group name Users is already taken.'] }));

    const errore = await api.groups.create({ name: 'Users' }).catch((e: unknown) => e);

    expect(errore).toBeInstanceOf(ApiError);
    expect((errore as ApiError).status).toBe(400);
    expect(apiErrors(errore)).toEqual(['Group name Users is already taken.']);
  });

  it('401 e 403 senza messaggio ne ricevono uno e avvisano l applicazione', async () => {
    const avvisi: number[] = [];
    setAccessDeniedHandler((status) => avvisi.push(status));

    fetchMock.mockResolvedValueOnce(risposta(403));
    expect(apiErrors(await api.users.get(1).catch((e: unknown) => e))).toEqual([
      'You do not have the privilege required for this operation.',
    ]);
    fetchMock.mockResolvedValueOnce(risposta(401));
    expect(apiErrors(await api.articoli.list({ sort: '', search: '', page: 1 }).catch((e: unknown) => e))).toEqual(['You must log in.']);

    expect(avvisi).toEqual([403, 401]);
  });

  it('un 401 delle chiamate di account non avvisa l applicazione', async () => {
    const avvisi: number[] = [];
    setAccessDeniedHandler((status) => avvisi.push(status));
    fetchMock.mockResolvedValue(risposta(401));

    await request('POST', '/api/account/change-password', {}).catch(() => {});

    expect(avvisi).toEqual([]);
  });

  it('se il server non e raggiungibile lo dice', async () => {
    fetchMock.mockRejectedValue(new TypeError('Failed to fetch'));
    expect(apiErrors(await api.me().catch((e: unknown) => e))).toEqual(['The server cannot be reached.']);
  });
});

describe('funzioni di supporto', () => {
  it('un clic ordina per la colonna, il secondo inverte', () => {
    expect(nextSort('', 'name')).toBe('name');
    expect(nextSort('name', 'name')).toBe('name_desc');
    expect(nextSort('name_desc', 'name')).toBe('name');
    expect(nextSort('name', 'id')).toBe('id');
  });

  it('basta uno dei privilegi richiesti', () => {
    const miei = ['Articolo_Create', 'Articolo_Read'];
    expect(hasAnyRole(miei, ['Admin', 'Articolo_Read'])).toBe(true);
    expect(hasAnyRole(miei, ['Admin'])).toBe(false);
    expect(hasAnyRole(miei, [])).toBe(false);
    expect(hasAnyRole([], ['Admin'])).toBe(false);
  });

  it('dopo l accesso si torna solo a indirizzi di questo sito', () => {
    expect(safeReturnUrl('/users/3/edit')).toBe('/users/3/edit');
    expect(safeReturnUrl('https://example.com/')).toBe('/');
    expect(safeReturnUrl('//example.com/')).toBe('/');
    expect(safeReturnUrl('/\\example.com')).toBe('/');
    expect(safeReturnUrl(null)).toBe('/');
  });
});
