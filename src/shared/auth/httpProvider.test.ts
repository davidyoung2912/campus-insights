import { describe, expect, it } from 'vitest'
import { COOKIE_HEADER, RENEW_BEFORE_MS, SESSION_ENDED_KEY, SESSION_MARKER_KEY, createHttpAuthProvider } from './httpProvider'
import { AuthError } from './provider'

const memory = () => {
  const data = new Map<string, string>()
  return { getItem: (k: string) => data.get(k) ?? null, setItem: (k: string, v: string) => void data.set(k, v), removeItem: (k: string) => void data.delete(k), data }
}

const session = (token = 'access-1') => ({ data: { accessToken: token, accessTokenExpiresAtUtc: '2026-12-06T00:15:00Z', refreshToken: '', refreshTokenExpiresAtUtc: '2026-12-13T00:00:00Z', user: { userId: 'u-1', displayName: 'Ana Analyst', email: 'demo.analyst@campusinsights.local', roles: ['ANALYST'] } } })
const reply = (status: number, body: unknown) => new Response(JSON.stringify(body), { status, headers: { 'content-type': 'application/json' } })

function setup(responses: Response[], over: { persistent?: ReturnType<typeof memory> } = {}) {
  const calls: { url: string; init: RequestInit }[] = []
  const queue = [...responses]
  const storage = memory()
  const persistent = over.persistent ?? memory()
  const provider = createHttpAuthProvider({
    baseUrl: '/api/v1', storage, persistent, now: () => 1000, online: () => true,
    fetch: ((url: string, init: RequestInit) => { calls.push({ url, init }); return Promise.resolve(queue.shift() ?? reply(500, {})) }) as typeof fetch,
  })
  return { provider, calls, storage, persistent }
}

const header = (c: { init: RequestInit }, name: string) => (c.init.headers as Record<string, string>)[name]

describe('signIn', () => {
  it('posts the credentials, keeps the token in memory and a marker (never a token) in storage', async () => {
    const { provider, calls, storage, persistent } = setup([reply(200, session())])
    const s = await provider.signIn({ identifier: ' demo.analyst ', password: 'pw', remember: true })
    expect(s.user).toMatchObject({ userId: 'u-1', displayName: 'Ana Analyst', roles: ['ANALYST'] })
    expect(provider.accessToken()).toBe('access-1')
    expect(calls[0].url).toBe('/api/v1/auth/login')
    expect(calls[0].init.body).toBe('{"identifier":"demo.analyst","password":"pw"}')
    expect(header(calls[0], COOKIE_HEADER)).toBe('persist')
    expect(header(calls[0], 'authorization')).toBeUndefined()
    expect(storage.data.get(SESSION_MARKER_KEY)).toBe('1')
    expect(persistent.data.get(SESSION_MARKER_KEY)).toBe('1')
    expect([...storage.data.values(), ...persistent.data.values()].some((v) => v.includes('access-1'))).toBe(false)
  })

  it('without "keep me signed in" asks for a session cookie and leaves nothing on the device', async () => {
    const { provider, calls, persistent } = setup([reply(200, session())])
    await provider.signIn({ identifier: 'a', password: 'b' })
    expect(header(calls[0], COOKIE_HEADER)).toBe('session')
    expect(persistent.data.size).toBe(0)
  })

  it('maps failures to AuthError codes without saying which half was wrong', async () => {
    const bad = setup([reply(401, { code: 'unauthenticated', correlationId: 'abc' })])
    await expect(bad.provider.signIn({ identifier: 'a', password: 'b' })).rejects.toMatchObject({ code: 'badCredentials', reference: 'ABC' })
    expect(bad.provider.current()).toBeNull()
    const limited = setup([reply(429, { code: 'rate_limited' })])
    await expect(limited.provider.signIn({ identifier: 'a', password: 'b' })).rejects.toBeInstanceOf(AuthError)
    const down = setup([reply(503, {})])
    await expect(down.provider.signIn({ identifier: 'a', password: 'b' })).rejects.toMatchObject({ code: 'unavailable' })
  })
})

describe('restore', () => {
  it('does nothing without a marker', async () => {
    const { provider, calls } = setup([])
    expect(await provider.restore()).toBe(false)
    expect(calls).toHaveLength(0)
  })

  it('refreshes through the cookie when a marker is present', async () => {
    const persistent = memory()
    persistent.setItem(SESSION_MARKER_KEY, '1')
    const { provider, calls } = setup([reply(200, session('access-2'))], { persistent })
    expect(await provider.restore()).toBe(true)
    expect(provider.accessToken()).toBe('access-2')
    expect(calls[0].url).toBe('/api/v1/auth/refresh')
    expect(header(calls[0], COOKIE_HEADER)).toBe('persist')
  })

  it('ends the session for good, and leaves a note, when the cookie is refused', async () => {
    const persistent = memory()
    persistent.setItem(SESSION_MARKER_KEY, '1')
    const { provider, storage } = setup([reply(401, { code: 'unauthenticated' })], { persistent })
    expect(await provider.restore()).toBe(false)
    expect(persistent.data.has(SESSION_MARKER_KEY)).toBe(false)
    expect(storage.data.get(SESSION_ENDED_KEY)).toBe('1')
  })

  it('keeps the marker when the network is down, so the next start tries again', async () => {
    const persistent = memory()
    persistent.setItem(SESSION_MARKER_KEY, '1')
    const { provider } = setup([reply(503, {})], { persistent })
    expect(await provider.restore()).toBe(false)
    expect(persistent.data.get(SESSION_MARKER_KEY)).toBe('1')
  })
})

describe('signOut', () => {
  it('tells the server, then forgets everything, and notifies listeners', async () => {
    const { provider, calls, storage, persistent } = setup([reply(200, session()), new Response(null, { status: 204 })])
    let notified = 0
    provider.subscribe(() => notified++)
    await provider.signIn({ identifier: 'a', password: 'b', remember: true })
    await provider.signOut()
    expect(calls[1].url).toBe('/api/v1/auth/logout')
    expect(header(calls[1], 'authorization')).toBe('Bearer access-1')
    expect(provider.current()).toBeNull()
    expect(provider.accessToken()).toBeNull()
    expect(storage.data.size + persistent.data.size).toBe(0)
    expect(notified).toBe(2)
  })

  it('still signs out here when the server cannot be reached', async () => {
    const { provider } = setup([reply(200, session()), reply(503, {})])
    await provider.signIn({ identifier: 'a', password: 'b' })
    await provider.signOut()
    expect(provider.current()).toBeNull()
  })
})

describe('renewal before expiry', () => {
  const jwt = (name: string) => `h.${btoa(JSON.stringify({ iat: 5_000, exp: 5_900, name }))}.s`
  const lifetime = 900_000
  const signedIn = async (responses: Response[]) => {
    let time = 1_000
    const calls: { url: string; init: RequestInit }[] = []
    const queue = [reply(200, session(jwt('first'))), ...responses]
    const provider = createHttpAuthProvider({
      baseUrl: '/api/v1', storage: memory(), now: () => time, online: () => true,
      fetch: ((url: string, init: RequestInit) => { calls.push({ url, init }); return Promise.resolve(queue.shift() ?? reply(500, {})) }) as typeof fetch,
    })
    await provider.signIn({ identifier: 'a', password: 'b' })
    calls.length = 0
    return { provider, calls, advance: (ms: number) => { time += ms } }
  }

  it('uses the token as it is while it has time left', async () => {
    const { provider, calls, advance } = await signedIn([reply(200, {})])
    advance(lifetime - RENEW_BEFORE_MS - 1)
    await provider.http.get('/x')
    expect(calls.map((c) => c.url)).toEqual(['/api/v1/x'])
  })

  it('renews first, once for requests made together, so none is sent with a token about to expire', async () => {
    const { provider, calls, advance } = await signedIn([reply(200, session(jwt('second'))), reply(200, {}), reply(200, {})])
    advance(lifetime - RENEW_BEFORE_MS)
    await Promise.all([provider.http.get('/x'), provider.http.get('/y')])
    expect(calls.map((c) => c.url)).toEqual(['/api/v1/auth/refresh', '/api/v1/x', '/api/v1/y'])
    expect(header(calls[1], 'authorization')).toBe(`Bearer ${jwt('second')}`)
  })

  it('sends nothing more once the renewal is refused', async () => {
    const { provider, calls, advance } = await signedIn([reply(401, { code: 'unauthenticated' })])
    advance(lifetime)
    await expect(provider.http.get('/x')).rejects.toMatchObject({ code: 'unauthenticated' })
    expect(calls.map((c) => c.url)).toEqual(['/api/v1/auth/refresh'])
    expect(provider.current()).toBeNull()
  })
})
