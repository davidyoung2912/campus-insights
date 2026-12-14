import { createHttp, type Http } from '../api/http'
import { isApiError } from '../api/errors'
import type { SessionResponse } from '../api/types'
import { productForDomain } from '../product/product'
import { AuthError, type AuthProvider, type Credentials, type Session } from './provider'

/**
 * A marker (never a token) saying "a session probably exists", so the app knows to try restoring it at start. The refresh token itself is an
 * httpOnly cookie the API sets, so page script never sees it; the access token (15 minutes) lives in memory only.
 */
export const SESSION_MARKER_KEY = 'campus-insights:session'
/** Set when the server ended this device's session; the sign-in page reads and clears it to say so once. */
export const SESSION_ENDED_KEY = 'campus-insights:session-ended'
/** The request header that asks the API to keep the refresh token in its httpOnly cookie. */
export const COOKIE_HEADER = 'x-ci-cookie'

type KeyValue = Pick<Storage, 'getItem' | 'setItem' | 'removeItem'>

export interface HttpAuthOptions {
  baseUrl: string
  /** Per-tab storage for the marker. */
  storage: KeyValue | null
  /** Device storage for "Remember me": holds the marker so the next start skips the sign-in page. */
  persistent?: KeyValue | null
  fetch?: typeof fetch
  now?: () => number
  timeoutMs?: number
  online?: () => boolean
}

/** How long before expiry the access token is renewed. Starting value, untuned. */
export const RENEW_BEFORE_MS = 60_000

/**
 * The token's lifetime from its own `iat` and `exp`. Both are the server's clock, so a device whose clock is wrong still renews on time.
 * Null when the token cannot be read; it is then renewed only after a 401.
 */
function lifetimeMs(token: string): number | null {
  try {
    const { iat, exp } = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/'))) as { iat?: unknown; exp?: unknown }
    return typeof iat === 'number' && typeof exp === 'number' && exp > iat ? (exp - iat) * 1000 : null
  } catch { return null }
}

const read = (kv: KeyValue | null | undefined): string | null => { try { return kv?.getItem(SESSION_MARKER_KEY) ?? null } catch { return null } }

/** The real sign-in provider: email or user name plus password against `/auth/login`, with refresh through the cookie. */
export function createHttpAuthProvider(opts: HttpAuthOptions): AuthProvider & { http: Http } {
  const now = opts.now ?? Date.now
  const listeners = new Set<() => void>()
  let current: Session | null = null
  let access: string | null = null
  let renewAt: number | null = null
  let remember = read(opts.persistent) !== null
  const cookieHeaders = (): Record<string, string> => ({ [COOKIE_HEADER]: remember ? 'persist' : 'session' })
  const hasMarker = () => read(opts.storage) !== null || read(opts.persistent) !== null

  const notify = () => listeners.forEach((l) => l())
  const mark = (on: boolean) => {
    try {
      if (on) opts.storage?.setItem(SESSION_MARKER_KEY, '1'); else opts.storage?.removeItem(SESSION_MARKER_KEY)
      if (on && remember) opts.persistent?.setItem(SESSION_MARKER_KEY, '1'); else opts.persistent?.removeItem(SESSION_MARKER_KEY)
    } catch { /* storage blocked: the session works until the page closes */ }
  }
  const take = (r: SessionResponse): Session => {
    access = r.accessToken
    const lifetime = lifetimeMs(access)
    renewAt = lifetime === null ? null : now() + lifetime - RENEW_BEFORE_MS
    mark(true)
    current = { signedInAt: now(), user: { userId: r.user.userId, displayName: r.user.displayName, email: r.user.email, roles: r.user.roles, accessDomain: r.user.accessDomain } }
    return current
  }
  const clear = () => { remember = false; access = null; renewAt = null; current = null; mark(false) }

  let restoring: Promise<boolean> | null = null
  const restore = (): Promise<boolean> => (restoring ??= (async () => {
    if (!hasMarker()) return current !== null
    try {
      take((await raw.post<{ data: SessionResponse }>('/auth/refresh', {}, { anonymous: true, headers: cookieHeaders() })).data)
      notify()
      return true
    } catch (e) {
      // A refused cookie is over for good (and the sign-in page says so once); a network failure keeps the marker for the next try.
      if (isApiError(e) && !e.retryable) {
        try { opts.storage?.setItem(SESSION_ENDED_KEY, '1') } catch { /* storage blocked: no note */ }
        clear(); notify()
      }
      return false
    }
  })().finally(() => { restoring = null }))

  const raw = createHttp({ baseUrl: opts.baseUrl, fetch: opts.fetch, timeoutMs: opts.timeoutMs, online: opts.online, token: () => access, expiring: () => access !== null && renewAt !== null && now() >= renewAt, refresh: () => restore(), onSignedOut: () => { clear(); notify() } })

  return {
    http: raw,
    current: () => current,
    accessToken: () => access,
    restore,
    async signIn(c: Credentials) {
      try {
        remember = c.remember === true
        const started = Date.now()
        const r = await raw.post<{ data: SessionResponse }>('/auth/login', { identifier: c.identifier.trim(), password: c.password }, { anonymous: true, headers: cookieHeaders() })
        // An account for the other product is signed out again before anything hears of it, so the page can say so without the app switching under it.
        if (c.product && productForDomain(r.data.user.accessDomain) !== c.product) {
          access = r.data.accessToken
          try { await raw.post('/auth/logout', {}, { headers: cookieHeaders() }) } catch { /* the server forgets it at expiry */ }
          clear()
          throw new AuthError('wrongProduct')
        }
        const wait = (c.minMs ?? 0) - (Date.now() - started)
        if (wait > 0) await new Promise<void>((done) => { setTimeout(done, wait) })
        const session = take(r.data)
        notify()
        return session
      } catch (e) {
        if (!isApiError(e)) throw e
        if (e.code === 'offline') throw new AuthError('offline')
        if (e.code === 'rateLimited') throw new AuthError('rateLimited', e.reference)
        if (e.code === 'unauthenticated') throw new AuthError('badCredentials', e.reference)
        if (e.code === 'invalid') throw new AuthError('invalid', e.reference)
        throw new AuthError('unavailable', e.reference)
      }
    },
    async signOut() {
      try {
        if (access) await raw.post('/auth/logout', {}, { headers: cookieHeaders() })
      } catch { /* the server forgets it at expiry; signing out here must not fail */ }
      clear()
      notify()
    },
    subscribe: (l) => { listeners.add(l); return () => { listeners.delete(l) } },
  }
}
