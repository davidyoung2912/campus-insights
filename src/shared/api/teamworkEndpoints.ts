/** Typed calls for working together (notes, collections, decisions, follows) and the export studio. */
import { http } from '../auth/instance'
import type {
  BuilderCatalogue, BuilderResult, DecisionList, Envelope, FollowList, FollowRequest, NoteThread, PageCollectionList, RecordDecisionRequest, SinceData, ViewShare,
} from './types'

const id = encodeURIComponent

export const getNoteThread = (noteId: string, signal?: AbortSignal) => http.get<Envelope<NoteThread>>(`/annotations/${id(noteId)}/thread`, { signal })
export const replyToNote = (noteId: string, body: string, mentionUserIds: string[]) => http.post<Envelope<NoteThread>>(`/annotations/${id(noteId)}/replies`, { body, mentionUserIds })
export const resolveNote = (noteId: string, resolved: boolean) => http.put<Envelope<NoteThread>>(`/annotations/${id(noteId)}/resolved`, { resolved })

export const getViewShares = (viewId: string, signal?: AbortSignal) => http.get<Envelope<ViewShare>>(`/saved-views/${id(viewId)}/shares`, { signal })
export const setViewShares = (viewId: string, share: ViewShare) => http.put<Envelope<ViewShare>>(`/saved-views/${id(viewId)}/shares`, share)

export const listPageCollections = (signal?: AbortSignal) => http.get<Envelope<PageCollectionList>>('/page-collections', { signal })
export const createPageCollection = (title: string, teamRoleCode?: string) => http.post<Envelope<PageCollectionList>>('/page-collections', { title, teamRoleCode })
export const addToPageCollection = (collectionId: string, title: string, route: string) => http.post<Envelope<PageCollectionList>>(`/page-collections/${id(collectionId)}/items`, { title, route })
export const removeFromPageCollection = (collectionId: string, itemId: string) => http.delete<Envelope<PageCollectionList>>(`/page-collections/${id(collectionId)}/items/${id(itemId)}`)
export const removePageCollection = (collectionId: string) => http.delete<Envelope<PageCollectionList>>(`/page-collections/${id(collectionId)}`)

export const listDecisions = (propertyId?: string, signal?: AbortSignal) => http.get<Envelope<DecisionList>>('/decisions', { query: { propertyId }, signal })
export const recordDecision = (body: RecordDecisionRequest) => http.post<Envelope<DecisionList>>('/decisions', body)
export const downloadMinutes = (packId: string) => http.getBlob(`/meeting-packs/${id(packId)}/minutes`)

export const listFollows = (signal?: AbortSignal) => http.get<Envelope<FollowList>>('/follows', { signal })
export const follow = (body: FollowRequest) => http.post<Envelope<FollowList>>('/follows', body)
export const unfollow = (followId: string) => http.delete<Envelope<FollowList>>(`/follows/${id(followId)}`)
export const getSince = (sinceUtc: string | undefined, signal?: AbortSignal) => http.get<Envelope<SinceData>>('/me/since', { query: { sinceUtc }, signal })

export const downloadActionRegister = (query: { format: 'CSV' | 'XLSX'; propertyId?: string; initiativeCode?: string; assignedToMe?: boolean }) =>
  http.getBlob('/exports/actions', { query: { ...query, assignedToMe: query.assignedToMe ? 'true' : undefined } })
export const downloadDatesCalendar = () => http.getBlob('/calendar/dates')
export const getBuilderCatalogue = (signal?: AbortSignal) => http.get<Envelope<BuilderCatalogue>>('/reports/builder/catalogue', { signal })
export const buildReport = (query: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<BuilderResult>>('/reports/builder', { query, signal })
export const downloadBuiltReport = (query: Record<string, string>, format: 'CSV' | 'XLSX') => http.getBlob('/exports/builder', { query: { ...query, format } })
