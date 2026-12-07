/** Why an API call failed. Screens choose wording from the code; `retryable` says whether trying again can help. */
export type ApiErrorCode = 'offline' | 'network' | 'timeout' | 'server' | 'notFound' | 'conflict' | 'forbidden' | 'unauthenticated' | 'invalid' | 'rateLimited'

const RETRYABLE: ReadonlySet<ApiErrorCode> = new Set(['offline', 'network', 'timeout', 'server', 'rateLimited'])

export class ApiError extends Error {
  readonly code: ApiErrorCode
  readonly status: number
  readonly retryable: boolean
  /** The server's correlation id for this failure, shown as secondary detail for support. Absent when the call never reached the server. */
  readonly reference?: string
  /** Field-level messages from a validation failure, keyed by the field name the server used. */
  readonly fieldErrors?: Readonly<Record<string, readonly string[]>>
  constructor(code: ApiErrorCode, o: { message?: string; status?: number; reference?: string; fieldErrors?: Record<string, string[]> } = {}) {
    super(o.message ?? code)
    this.name = 'ApiError'
    this.code = code
    this.status = o.status ?? 0
    this.retryable = RETRYABLE.has(code)
    if (o.reference) this.reference = o.reference
    if (o.fieldErrors) this.fieldErrors = o.fieldErrors
  }
}

export const isApiError = (e: unknown): e is ApiError => e instanceof ApiError

/** A correlation id made safe to print: letters, digits, colon, dash and underscore only, at most 40 characters, upper case for reading aloud. */
export function referenceOf(raw: unknown): string | undefined {
  if (typeof raw !== 'string') return undefined
  const clean = raw.replace(/[^A-Za-z0-9:_-]/g, '').slice(0, 40)
  return clean ? clean.toUpperCase() : undefined
}

/** The server's stable problem codes (`ErrorCodes` in the API), by name. */
const BY_PROBLEM_CODE: Readonly<Record<string, ApiErrorCode>> = {
  validation_failed: 'invalid',
  unauthenticated: 'unauthenticated',
  forbidden: 'forbidden',
  not_found: 'notFound',
  conflict: 'conflict',
  rate_limited: 'rateLimited',
  server_error: 'server',
}

const BY_STATUS: Readonly<Record<number, ApiErrorCode>> = { 400: 'invalid', 401: 'unauthenticated', 403: 'forbidden', 404: 'notFound', 409: 'conflict', 422: 'invalid', 429: 'rateLimited' }

/** Turns a Problem Details body (RFC 9457) and status into an `ApiError`. The body's `code` wins; the status is the fallback. */
export function errorFor(status: number, body: unknown, headerReference?: string | null): ApiError {
  const o = body && typeof body === 'object' ? (body as Record<string, unknown>) : {}
  const named = typeof o.code === 'string' ? BY_PROBLEM_CODE[o.code] : undefined
  const code = named ?? BY_STATUS[status] ?? (status >= 500 ? 'server' : 'invalid')
  const rawErrors = o.errors && typeof o.errors === 'object' ? (o.errors as Record<string, unknown>) : undefined
  const fieldErrors = rawErrors
    ? Object.fromEntries(Object.entries(rawErrors).filter((e): e is [string, string[]] => Array.isArray(e[1])).map(([k, v]) => [k, v.filter((m): m is string => typeof m === 'string')]))
    : undefined
  return new ApiError(code, {
    message: typeof o.title === 'string' ? o.title : code,
    status,
    reference: referenceOf(o.correlationId) ?? referenceOf(headerReference),
    ...(fieldErrors && Object.keys(fieldErrors).length ? { fieldErrors } : {}),
  })
}
