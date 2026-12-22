import type { ProductId } from '../product/product'
/** The person the server says is signed in. Tokens are never part of a `Session`. */
export interface SessionUser {
  /** The user's public id (a GUID). */
  userId: string
  displayName: string
  email: string
  roles: readonly string[]
  /** EMPLOYEE, INVESTOR, UNIVERSITY_PARTNER, PLATFORM_ADMIN, RESIDENT, HOUSEHOLD (roommate) and LIVING_STAFF (Campus Living), FAMILY, VENDOR (Crew), PROSPECT (Leasing), LEASING_STAFF (Leasing staff) or CONNECT. Convenience for the client; the server decides access. */
  accessDomain: string
}

export interface Session {
  signedInAt: number
  user: SessionUser
}

export interface Credentials {
  /** Email address or demo user name, e.g. `demo.analyst`. */
  identifier: string
  password: string
  /** Keep this device signed in across app starts until sign-out. */
  remember?: boolean
  /** Hold the session back (and so the move off the sign-in page) until at least this many milliseconds have passed since the call began. */
  minMs?: number
  /** The product whose sign-in page this is. An account that belongs to the other product is signed out again at once and refused with `wrongProduct`. */
  product?: ProductId
}

export type AuthErrorCode = 'badCredentials' | 'invalid' | 'rateLimited' | 'unavailable' | 'offline' | 'wrongProduct'

export class AuthError extends Error {
  readonly code: AuthErrorCode
  readonly reference?: string
  constructor(code: AuthErrorCode, reference?: string) {
    super(code)
    this.code = code
    this.name = 'AuthError'
    if (reference) this.reference = reference
  }
}

/** What screens and the API layer depend on. */
export interface AuthProvider {
  current(): Session | null
  signIn(credentials: Credentials): Promise<Session>
  signOut(): Promise<void>
  /** The access token for API calls, or null when signed out. It lives in memory only. */
  accessToken(): string | null
  /** Try to get a new access token from the refresh cookie (page load, or after a 401). True when signed in afterwards. */
  restore(): Promise<boolean>
  subscribe(listener: () => void): () => void
}
