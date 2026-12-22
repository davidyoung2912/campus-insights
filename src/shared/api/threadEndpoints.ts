/** Typed calls for conversations on records. Posting and pinning return the whole refreshed thread. */
import { http } from '../auth/instance'
import type { Envelope, ThreadPostRequest, ThreadPresence, ThreadMark, ThreadSubjectType, ThreadView } from './types'

/** Which staff audience is asking: Campus Insights, or a team app with its own routes. */
export type ThreadBase = '' | '/living/team' | '/leasing/team'

const message = (base: ThreadBase, id: string) => `${base}/threads/messages/${encodeURIComponent(id)}`

export const getThread = (base: ThreadBase, subjectType: ThreadSubjectType, subjectId: string, mark: string, signal?: AbortSignal) => http.get<Envelope<ThreadView>>(`${base}/threads`, { query: { subjectType, subjectId, mark: mark || undefined }, signal })
export const addThreadMessage = (base: ThreadBase, body: ThreadPostRequest) => http.post<Envelope<ThreadView>>(`${base}/threads/messages`, body)
export const editThreadMessage = (base: ThreadBase, id: string, text: string) => http.put<void>(message(base, id), { text })
export const withdrawThreadMessage = (base: ThreadBase, id: string) => http.delete<void>(message(base, id))
export const setThreadReaction = (base: ThreadBase, id: string, code: string, on: boolean) => (on ? http.put<void>(`${message(base, id)}/reactions/${code}`) : http.delete<void>(`${message(base, id)}/reactions/${code}`))
export const setThreadStands = (base: ThreadBase, subjectType: ThreadSubjectType, subjectId: string, mark: string, text: string, seenAtUtc?: string) => http.put<Envelope<ThreadView>>(`${base}/threads/stands`, { subjectType, subjectId, mark, text, seenAtUtc })
export const markThreadRead = (base: ThreadBase, subjectType: ThreadSubjectType, subjectId: string, mark: string, messageId: string) => http.put<void>(`${base}/threads/read`, { subjectType, subjectId, mark, messageId })
export const listThreadMarks = (propertyId: string, signal?: AbortSignal) => http.get<Envelope<ThreadMark[]>>('/threads/marks', { query: { propertyId }, signal })
export const hereOnThread = (base: ThreadBase, subjectType: ThreadSubjectType, subjectId: string, mark: string, signal?: AbortSignal) => http.post<Envelope<ThreadPresence>>(`${base}/threads/presence`, { subjectType, subjectId, mark }, { signal })
