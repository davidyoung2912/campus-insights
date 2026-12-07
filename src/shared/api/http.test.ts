import { describe, expect, it } from 'vitest'
import { createHttp } from './http'
import { isApiError } from './errors'

const json = (status: number, body: unknown, headers: Record<string, string> = {}) => new Response(JSON.stringify(body), { status, headers: { 'content-type': 'application/json', ...headers } })

function setup(responses: Response[], over: { token?: string | null; refresh?: () => Promise<boolean> } = {}) {
  const calls: { url: string; init: RequestInit }[] = []
  const queue = [...responses]
  const http = createHttp({
    baseUrl: '/api/v1',
    token: () => (over.token === undefined ? 'tok' : over.token),
    refresh: over.refresh ?? (() => Promise.resolve(false)),
    online: () => true,
    fetch: ((url: string, init: RequestInit) => { calls.push({ url, init }); return Promise.resolve(queue.shift()!) }) as typeof fetch,
  })
  return { http, calls }
}

describe('createHttp', () => {
  it('sends the bearer token and the query, and returns the parsed body', async () => {
    const { http, calls } = setup([json(200, { data: 1 })])
    expect(await http.get('/x', { query: { a: 'b c', skip: undefined } })).toEqual({ data: 1 })
    expect(calls[0].url).toBe('/api/v1/x?a=b%20c')
    expect((calls[0].init.headers as Record<string, string>).authorization).toBe('Bearer tok')
    expect(calls[0].init.credentials).toBe('include')
  })

  it('omits the token for anonymous calls', async () => {
    const { http, calls } = setup([json(200, {})])
    await http.post('/auth/login', { a: 1 }, { anonymous: true })
    expect((calls[0].init.headers as Record<string, string>).authorization).toBeUndefined()
    expect(calls[0].init.body).toBe('{"a":1}')
  })

  it('refreshes once on 401 and retries', async () => {
    const { http, calls } = setup([json(401, {}), json(200, { ok: true })], { refresh: () => Promise.resolve(true) })
    expect(await http.get('/x')).toEqual({ ok: true })
    expect(calls).toHaveLength(2)
  })

  it('reports the session as over when the refresh fails', async () => {
    let signedOut = 0
    const calls: number[] = []
    const http = createHttp({ baseUrl: '', token: () => 't', refresh: () => Promise.resolve(false), online: () => true, onSignedOut: () => signedOut++, fetch: (() => { calls.push(1); return Promise.resolve(json(401, {})) }) as typeof fetch })
    await expect(http.get('/x')).rejects.toMatchObject({ code: 'unauthenticated' })
    expect(signedOut).toBe(1)
    expect(calls).toHaveLength(1)
  })

  it('maps problem details to an ApiError with the reference', async () => {
    const { http } = setup([json(404, { code: 'not_found', title: 'Not found.', correlationId: 'abc' })])
    const e = await http.get('/x').catch((x) => x)
    expect(isApiError(e)).toBe(true)
    expect(e).toMatchObject({ code: 'notFound', status: 404, reference: 'ABC' })
  })

  it('fails fast when offline and on a network error', async () => {
    const offline = createHttp({ baseUrl: '', token: () => null, refresh: () => Promise.resolve(false), online: () => false })
    await expect(offline.get('/x')).rejects.toMatchObject({ code: 'offline', retryable: true })
    const broken = createHttp({ baseUrl: '', token: () => null, refresh: () => Promise.resolve(false), online: () => true, fetch: (() => Promise.reject(new Error('down'))) as typeof fetch })
    await expect(broken.get('/x')).rejects.toMatchObject({ code: 'network' })
  })

  it('handles an empty 204 body', async () => {
    const { http } = setup([new Response(null, { status: 204 })])
    expect(await http.delete('/x')).toBeUndefined()
  })
})
