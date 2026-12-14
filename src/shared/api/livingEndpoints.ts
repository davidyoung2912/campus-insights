import { http } from '../auth/instance'
import type { DeliveryLogData, Envelope, LivingMeData, NotificationPrefsData, NotificationPrefsRequest, TouchpointDetailData, TouchpointListData, TouchpointRespondRequest, TouchpointSummaryData } from './types'

/** Campus Living reads and writes. None takes an identifier: "me" is whoever the token says, resolved on the server. */
export const getLivingMe = (signal?: AbortSignal) => http.get<Envelope<LivingMeData>>('/living/me', { signal })

/** Remembers that the resident has seen the current lease phase (the phase introduction calls it). */
export const markPhaseSeen = () => http.post<Envelope<LivingMeData>>('/living/me/phase-seen')

/** Demonstration only: moves the demonstration resident to the next lease phase. Answers 404 when the switch is off, 403 for a real resident, 409 in the last phase. */
export const advanceDemoPhase = () => http.post<Envelope<LivingMeData>>('/living/demo/next-phase')

/** The notices, status updates, requests, acknowledgements and pulses the resident has received. `view` is all, needs-you, open or done. */
export const listTouchpoints = (kind: string | undefined, view: string | undefined, signal?: AbortSignal) =>
  http.get<Envelope<TouchpointListData>>('/living/touchpoints', { query: { kind, view }, signal })

/** How many things wait on the resident and how many are unopened (the bell and Home). */
export const getTouchpointSummary = (signal?: AbortSignal) => http.get<Envelope<TouchpointSummaryData>>('/living/touchpoints/summary', { signal })

/** One touchpoint with its events and, for an acknowledgement, the exact wording and version. The id is the touchpoint's public id. */
export const getTouchpoint = (id: string, signal?: AbortSignal) => http.get<Envelope<TouchpointDetailData>>(`/living/touchpoints/${id}`, { signal })

/** One resident action on a touchpoint: SEE, ACKNOWLEDGE, DISPUTE, COMPLETE, DECLINE, EXTEND, ANSWER, SKIP or DISMISS. */
export const respondToTouchpoint = (id: string, body: TouchpointRespondRequest) => http.post<Envelope<TouchpointDetailData>>(`/living/touchpoints/${id}/respond`, body)

export const getNotificationPrefs = (signal?: AbortSignal) => http.get<Envelope<NotificationPrefsData>>('/living/notification-preferences', { signal })

export const saveNotificationPrefs = (body: NotificationPrefsRequest) => http.put<Envelope<NotificationPrefsData>>('/living/notification-preferences', body)

/** What would have been sent under the resident's current choices. Nothing is sent anywhere. */
export const getDeliveryLog = (signal?: AbortSignal) => http.get<Envelope<DeliveryLogData>>('/living/delivery-log', { signal })
