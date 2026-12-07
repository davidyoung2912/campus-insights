import { http } from '../auth/instance'
import type {
  ActionComment, ActionCreateRequest, ActionItem, ActionUpdateRequest, DashboardData, Envelope, ExceptionCreateRequest, ExceptionDetail, ExceptionSummary, ExceptionUpdateRequest,
  FilterContextData, Notification, Page, UserContext, WorkspaceData,
} from './types'

/** Typed reads of the identity and reference endpoints. Each returns the whole envelope, so screens can show the response's own freshness. */
export const getMe = (signal?: AbortSignal) => http.get<Envelope<UserContext>>('/me', { signal })

export const getWorkspace = (personaCode: string | null, signal?: AbortSignal) =>
  http.get<Envelope<WorkspaceData>>('/workspace', { query: { personaCode: personaCode ?? undefined }, signal })

export const getFilterContext = (signal?: AbortSignal) => http.get<Envelope<FilterContextData>>('/filters/context', { signal })

/** A composite dashboard page (`leasing`, `regional`, `property`, `executive`, `operations` or `finance`): one call per page. The server ignores filters it does not use. */
export type DashboardPage = 'leasing' | 'regional' | 'property' | 'executive' | 'operations' | 'finance' | 'facilities' | 'marketing'
export const getDashboard = (page: DashboardPage, filters: Record<string, string>, signal?: AbortSignal) =>
  http.get<Envelope<DashboardData>>(`/dashboards/${page}`, { query: filters, signal })

/** Actions and exceptions (Phase 7a API). Ids are public GUIDs; a record outside the user's scope is a 404. */
export const listActions = (q: { propertyId?: string; status?: string; assignedToMe?: boolean; pageSize?: number }, signal?: AbortSignal) =>
  http.get<Envelope<Page<ActionItem>>>('/actions', { query: q, signal })
export const getAction = (id: string, signal?: AbortSignal) => http.get<Envelope<ActionItem>>(`/actions/${id}`, { signal })
export const createAction = (body: ActionCreateRequest) => http.post<Envelope<ActionItem>>('/actions', body)
export const updateAction = (id: string, body: ActionUpdateRequest) => http.patch<Envelope<ActionItem>>(`/actions/${id}`, body)
export const addActionComment = (id: string, commentText: string) => http.post<Envelope<ActionComment>>(`/actions/${id}/comments`, { commentText })

export const listExceptions = (q: { propertyId?: string; status?: string; pageSize?: number }, signal?: AbortSignal) =>
  http.get<Envelope<Page<ExceptionSummary>>>('/exceptions', { query: q, signal })
export const getException = (id: string, signal?: AbortSignal) => http.get<Envelope<ExceptionDetail>>(`/exceptions/${id}`, { signal })
export const createException = (body: ExceptionCreateRequest) => http.post<Envelope<ExceptionDetail>>('/exceptions', body)
export const updateException = (id: string, body: ExceptionUpdateRequest) => http.patch<Envelope<ExceptionDetail>>(`/exceptions/${id}`, body)

export const listNotifications = (q: { unreadOnly?: boolean; pageSize?: number }, signal?: AbortSignal) =>
  http.get<Envelope<Page<Notification>>>('/notifications', { query: q, signal })
export const markNotificationRead = (id: string) => http.post<Envelope<Notification>>(`/notifications/${id}/read`)
