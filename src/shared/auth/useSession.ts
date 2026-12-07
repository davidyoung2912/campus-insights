import { useSyncExternalStore } from 'react'
import { authProvider } from './instance'
import type { Session } from './provider'

/** The signed-in session, or null. Re-renders on sign-in, sign-out and a refresh that ends the session. */
export const useSession = (): Session | null => useSyncExternalStore(authProvider.subscribe, authProvider.current, authProvider.current)
