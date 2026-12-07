import { API_BASE } from '../api/http'
import { deviceStore, sessionStore } from '../data/deviceStorage'
import { createHttpAuthProvider } from './httpProvider'

/** `VITE_API_URL` is empty in development (the Vite proxy forwards `/api`), or an absolute address for a deployed build. */
const base = (import.meta.env.VITE_API_URL as string | undefined)?.trim() || API_BASE

/** The one sign-in provider for the app. Its HTTP client carries the bearer token and the silent refresh. */
export const authProvider = createHttpAuthProvider({ baseUrl: base, storage: sessionStore(), persistent: deviceStore() })
export const http = authProvider.http
