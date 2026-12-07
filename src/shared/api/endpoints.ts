import { http } from '../auth/instance'
import type { DashboardData, Envelope, FilterContextData, UserContext, WorkspaceData } from './types'

/** Typed reads of the identity and reference endpoints. Each returns the whole envelope, so screens can show the response's own freshness. */
export const getMe = (signal?: AbortSignal) => http.get<Envelope<UserContext>>('/me', { signal })

export const getWorkspace = (personaCode: string | null, signal?: AbortSignal) =>
  http.get<Envelope<WorkspaceData>>('/workspace', { query: { personaCode: personaCode ?? undefined }, signal })

export const getFilterContext = (signal?: AbortSignal) => http.get<Envelope<FilterContextData>>('/filters/context', { signal })

/** A composite dashboard page (`leasing`, `regional` or `property`): one call per page. The server ignores filters it does not use. */
export const getDashboard = (page: 'leasing' | 'regional' | 'property', filters: Record<string, string>, signal?: AbortSignal) =>
  http.get<Envelope<DashboardData>>(`/dashboards/${page}`, { query: filters, signal })
