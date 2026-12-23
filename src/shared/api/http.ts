import { ApiError, errorFor } from './errors'

/** The API route root. In development the Vite proxy forwards it to the API, so it is same-origin. */
export const API_BASE = '/api/v1'

export interface HttpOptions {
  /** Prefix, e.g. `/api/v1` or `https://api.example.com/api/v1`. */
  baseUrl: string
  fetch?: typeof fetch
  /** The current access token, or null when signed out. */
  token: () => string | null
  /** Swap the refresh cookie for a new session. Resolves true when a new access token is now available. */
  refresh: () => Promise<boolean>
  /** True when the access token is about to expire, so it is renewed before the request rather than after a 401. */
  expiring?: () => boolean
  /** Called when a refresh fails: the session is over. */
  onSignedOut?: () => void
  timeoutMs?: number
  online?: () => boolean
}

export interface RequestOptions {
  query?: Record<string, string | number | boolean | undefined>
  body?: unknown
  signal?: AbortSignal
  /** Do not attach the bearer token or try to refresh (sign-in and refresh themselves). */
  anonymous?: boolean
  /** Extra request headers (the sign-in calls ask for the refresh cookie this way). */
  headers?: Record<string, string>
  /** Return the body as a Blob (a file) instead of parsing JSON. */
  asBlob?: boolean
}

export interface Http {
  get<T>(path: string, o?: RequestOptions): Promise<T>
  post<T>(path: string, body?: unknown, o?: RequestOptions): Promise<T>
  put<T>(path: string, body?: unknown, o?: RequestOptions): Promise<T>
  patch<T>(path: string, body?: unknown, o?: RequestOptions): Promise<T>
  delete<T>(path: string, o?: RequestOptions): Promise<T>
  /** A file (a CSV export): same token, refresh and error handling as the JSON calls. */
  getBlob(path: string, o?: RequestOptions): Promise<Blob>
  /** A file the server builds from a document sent to it. */
  postBlob(path: string, body: unknown, o?: RequestOptions): Promise<Blob>
}

/** The correlation header the API sets on every response (also in the problem body). */
export const CORRELATION_HEADER = 'x-correlation-id'

/** Says a change was confirmed from a step Winston prepared, so the audit trail can note it. It grants nothing. */
export const WINSTON_STEP_HEADER = 'x-winston-step'
let winstonStep = false

/** Marks the requests that `run` starts before its first await; a request made later is not marked. */
export function viaWinston<T>(run: () => T): T {
  winstonStep = true
  try { return run() } finally { winstonStep = false }
}

/** A small fetch wrapper: bearer token, renewal just before expiry, one silent refresh on 401, a timeout, and every failure as an `ApiError`. */
export function createHttp(opts: HttpOptions): Http {
  const doFetch = opts.fetch ?? ((...a: Parameters<typeof fetch>) => fetch(...a))
  const timeoutMs = opts.timeoutMs ?? 15_000
  const online = opts.online ?? (() => typeof navigator === 'undefined' || navigator.onLine !== false)
  let refreshing: Promise<boolean> | null = null

  const refreshOnce = () => (refreshing ??= opts.refresh().catch(() => false).finally(() => { refreshing = null }))

  const send = async (method: string, path: string, o: RequestOptions): Promise<Response> => {
    if (!online()) throw new ApiError('offline')
    const query = o.query ? Object.entries(o.query).filter(([, v]) => v !== undefined).map(([k, v]) => `${encodeURIComponent(k)}=${encodeURIComponent(String(v))}`).join('&') : ''
    const url = `${opts.baseUrl}${path}${query ? `?${query}` : ''}`
    const headers: Record<string, string> = { accept: o.asBlob ? 'text/csv' : 'application/json' }
    if (o.body !== undefined) headers['content-type'] = 'application/json'
    if (o.headers) Object.assign(headers, o.headers)
    const token = o.anonymous ? null : opts.token()
    if (token) headers.authorization = `Bearer ${token}`
    const timeout = new AbortController()
    const timer = setTimeout(() => timeout.abort(), timeoutMs)
    const onAbort = () => timeout.abort()
    o.signal?.addEventListener('abort', onAbort)
    try {
      return await doFetch(url, { method, headers, credentials: 'include', body: o.body === undefined ? undefined : JSON.stringify(o.body), signal: timeout.signal })
    } catch {
      throw new ApiError(o.signal?.aborted ? 'network' : timeout.signal.aborted ? 'timeout' : 'network')
    } finally {
      clearTimeout(timer)
      o.signal?.removeEventListener('abort', onAbort)
    }
  }

  const request = async <T>(method: string, path: string, options: RequestOptions = {}): Promise<T> => {
    // Read before any await, while `viaWinston` still holds the mark.
    const o = winstonStep ? { ...options, headers: { ...options.headers, [WINSTON_STEP_HEADER]: '1' } } : options
    if (!o.anonymous && opts.expiring?.() && online() && !(await refreshOnce()) && !opts.token()) {
      // The renewal was refused and the session is gone: sending without a token could only be a 401.
      throw new ApiError('unauthenticated', { status: 401, message: 'signedOut' })
    }
    let res = await send(method, path, o)
    if (res.status === 401 && !o.anonymous) {
      if (await refreshOnce()) res = await send(method, path, o)
      else {
        opts.onSignedOut?.()
        throw new ApiError('unauthenticated', { status: 401, message: 'signedOut' })
      }
    }
    if (res.ok && o.asBlob) return (await res.blob()) as T
    const text = res.status === 204 ? '' : await res.text().catch(() => '')
    let parsed: unknown
    if (text) {
      try { parsed = JSON.parse(text) } catch { /* not JSON: leave undefined */ }
    }
    if (!res.ok) throw errorFor(res.status, parsed, res.headers.get(CORRELATION_HEADER))
    return parsed as T
  }

  return {
    get: (path, o) => request('GET', path, o),
    post: (path, body, o) => request('POST', path, { ...o, body }),
    put: (path, body, o) => request('PUT', path, { ...o, body }),
    patch: (path, body, o) => request('PATCH', path, { ...o, body }),
    delete: (path, o) => request('DELETE', path, o),
    getBlob: (path, o) => request('GET', path, { ...o, asBlob: true }),
    postBlob: (path, body, o) => request('POST', path, { ...o, body, asBlob: true }),
  }
}
