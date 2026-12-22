import { http } from '../auth/instance'
import type { CommMeasures, CommSettings, CommSettingsRequest, CoverData, CoverRequest, CoverSummary, DeliveryActivity, DutyHandoffRequest, Envelope, HandoffOptions, Inbox } from './types'

/** One inbox, notice choices, cover, delivery activity and measures (collaboration C1c). A row is acted on through its own record's endpoint. */
const id = encodeURIComponent

export const getInbox = (signal?: AbortSignal) => http.get<Envelope<Inbox>>('/me/inbox', { signal })
export const snoozeInboxRow = (subjectType: string, subjectId: string, untilUtc: string) => http.post<Envelope<Inbox>>('/me/inbox/snoozes', { subjectType, subjectId, untilUtc })
export const unsnoozeInboxRow = (subjectType: string, subjectId: string) => http.delete<Envelope<Inbox>>(`/me/inbox/snoozes/${id(subjectType)}/${id(subjectId)}`)
export const sendInboxReminder = (sourceCode: string, rowId: string) => http.post<Envelope<{ name: string }>>('/me/inbox/reminders', { sourceCode, rowId })
export const markInboxRead = (notificationIds: string[]) => http.post<Envelope<{ read: number }>>('/me/inbox/read', { notificationIds })

export const getHandoffOptions = (signal?: AbortSignal) => http.get<Envelope<HandoffOptions>>('/duty-handoffs/options', { signal })
export const sendDutyHandoff = (body: DutyHandoffRequest) => http.post<Envelope<Inbox>>('/duty-handoffs', body)
export const acceptDutyHandoff = (handoffId: string) => http.post<Envelope<Inbox>>(`/duty-handoffs/${id(handoffId)}/accept`, {})
export const finishDutyHandoff = (handoffId: string) => http.post<Envelope<Inbox>>(`/duty-handoffs/${id(handoffId)}/done`, {})
export const returnDutyHandoff = (handoffId: string, reason: string) => http.post<Envelope<Inbox>>(`/duty-handoffs/${id(handoffId)}/return`, { reason })

/** The Living and Leasing team inboxes (MYW-09): each audience has its own routes. */
export type TeamApp = 'living' | 'leasing'
export const getTeamInbox = (app: TeamApp, signal?: AbortSignal) => http.get<Envelope<Inbox>>(`/${app}/team/inbox`, { signal })
export const getTeamHandoffOptions = (app: TeamApp, signal?: AbortSignal) => http.get<Envelope<HandoffOptions>>(`/${app}/team/inbox/handoff-options`, { signal })
export const sendTeamHandoff = (app: TeamApp, body: DutyHandoffRequest) => http.post<Envelope<Inbox>>(`/${app}/team/inbox/handoffs`, body)

export const getCommSettings = (signal?: AbortSignal) => http.get<Envelope<CommSettings>>('/communications/preferences', { signal })
export const saveCommSettings = (body: CommSettingsRequest) => http.put<Envelope<CommSettings>>('/communications/preferences', body)
export const muteSubject = (subjectType: string, subjectId: string) => http.post<Envelope<CommSettings>>('/communications/mutes', { subjectType, subjectId })
export const unmuteSubject = (subjectType: string, subjectId: string) => http.delete<Envelope<CommSettings>>(`/communications/mutes/${id(subjectType)}/${id(subjectId)}`)

export const getCover = (signal?: AbortSignal) => http.get<Envelope<CoverData>>('/me/cover', { signal })
export const addCover = (body: CoverRequest) => http.post<Envelope<CoverData>>('/me/cover', body)
export const cancelCover = (absenceId: string) => http.delete<Envelope<CoverData>>(`/me/cover/${id(absenceId)}`)
export const getCoverSummary = (absenceId: string, signal?: AbortSignal) => http.get<Envelope<CoverSummary>>(`/me/cover/${id(absenceId)}/summary`, { signal })

export const getDeliveryActivity = (entityType: string, entityId: string, signal?: AbortSignal) => http.get<Envelope<DeliveryActivity[]>>(`/communications/activity/${id(entityType)}/${id(entityId)}`, { signal })
export const getCommMeasures = (signal?: AbortSignal) => http.get<Envelope<CommMeasures>>('/communications/measures', { signal })
