import { http } from '../auth/instance'
import type { Envelope, FilterContextData, UserContext, WorkspaceData } from './types'

/** Typed reads of the identity and reference endpoints. Each returns the whole envelope, so screens can show the response's own freshness. */
export const getMe = (signal?: AbortSignal) => http.get<Envelope<UserContext>>('/me', { signal })

export const getWorkspace = (personaCode: string | null, signal?: AbortSignal) =>
  http.get<Envelope<WorkspaceData>>('/workspace', { query: { personaCode: personaCode ?? undefined }, signal })

export const getFilterContext = (signal?: AbortSignal) => http.get<Envelope<FilterContextData>>('/filters/context', { signal })
