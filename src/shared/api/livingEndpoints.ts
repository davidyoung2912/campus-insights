import { http } from '../auth/instance'
import type { ConnectRelayShownData, ArrivalData, DeliveryLogData, InspectionData, InspectionSaveRequest, ReadinessActRequest, ReadinessData, Envelope, LivingMeData, NotificationPrefsData, NotificationPrefsRequest, TouchpointDetailData, TouchpointListData, TouchpointRespondRequest, TouchpointSummaryData } from './types'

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

/** The move-in checklist, with progress worked out by the server. */
export const getReadiness = (signal?: AbortSignal) => http.get<Envelope<ReadinessData>>('/living/readiness', { signal })

/** One action on a checklist item (START, COMPLETE, REFERENCE or RESET). The item is named by its catalogue code. */
export const actOnReadiness = (itemCode: string, body: ReadinessActRequest) => http.post<Envelope<ReadinessData>>(`/living/readiness/${encodeURIComponent(itemCode)}/act`, body)

export const getArrival = (signal?: AbortSignal) => http.get<Envelope<ArrivalData>>('/living/arrival', { signal })

/** Books a move-in slot by its public id; a full or past slot answers 409. */
export const bookArrival = (slotId: string) => http.post<Envelope<ArrivalData>>('/living/arrival/booking', { slotId })

export const cancelArrival = () => http.delete<Envelope<ArrivalData>>('/living/arrival/booking')

export const getInspection = (signal?: AbortSignal) => http.get<Envelope<InspectionData>>('/living/inspection', { signal })

export const saveInspectionArea = (areaCode: string, body: InspectionSaveRequest) => http.put<Envelope<InspectionData>>(`/living/inspection/${encodeURIComponent(areaCode)}`, body)

export const submitInspection = () => http.post<Envelope<InspectionData>>('/living/inspection/submit')

/** Resource and calendar links and relayed emergency notices that Campus Connect shares for the resident's own property. No identifier: the property comes from the token. */
export const getLivingConnect = (signal?: AbortSignal) => http.get<Envelope<ConnectRelayShownData>>('/living/connect', { signal })
