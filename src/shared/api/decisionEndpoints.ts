import { http } from '../auth/instance'
import type { CalibrationData, DecisionActualRequest, DecisionAskDetail, DecisionAskList, DecisionAskRequest, Envelope, MeetingDetail, MeetingTopicRequest } from './types'

/** Decision requests and the people and topics of a meeting (collaboration C8). */
const id = encodeURIComponent
const one = (requestId: string) => `/decision-requests/${id(requestId)}`

export const listDecisionRequests = (signal?: AbortSignal) => http.get<Envelope<DecisionAskList>>('/decision-requests', { signal })
export const getDecisionRequest = (requestId: string, signal?: AbortSignal) => http.get<Envelope<DecisionAskDetail>>(one(requestId), { signal })
export const askForDecision = (body: DecisionAskRequest) => http.post<Envelope<DecisionAskDetail>>('/decision-requests', body)
export const giveDecisionView = (requestId: string, response: string, option: number | undefined, note: string | undefined) => http.put<Envelope<DecisionAskDetail>>(`${one(requestId)}/view`, { response, option, note })
export const sendDecisionText = (requestId: string, step: 'return' | 'answer', text: string) => http.post<Envelope<DecisionAskDetail>>(`${one(requestId)}/${step}`, { text })
export const decideRequest = (requestId: string, option: number, reason: string) => http.post<Envelope<DecisionAskDetail>>(`${one(requestId)}/decide`, { option, reason })
export const withdrawDecisionRequest = (requestId: string) => http.post<Envelope<DecisionAskDetail>>(`${one(requestId)}/withdraw`, {})
export const reviewDecision = (requestId: string, outcome: string, note: string, actuals: DecisionActualRequest[]) => http.post<Envelope<DecisionAskDetail>>(`${one(requestId)}/review`, { outcome, note, actuals })
export const getDecisionCalibration = (signal?: AbortSignal) => http.get<Envelope<CalibrationData>>('/decision-requests/calibration', { signal })

const pack = (packId: string) => `/meeting-packs/${id(packId)}`
export const getMeeting = (packId: string, signal?: AbortSignal) => http.get<Envelope<MeetingDetail>>(`${pack(packId)}/meeting`, { signal })
export const setMeetingAttendees = (packId: string, attendeeIds: string[], facilitatorId: string | undefined) => http.put<Envelope<MeetingDetail>>(`${pack(packId)}/attendees`, { attendeeIds, facilitatorId })
export const addMeetingTopic = (packId: string, body: MeetingTopicRequest) => http.post<Envelope<MeetingDetail>>(`${pack(packId)}/topics`, body)
export const setMeetingTopic = (packId: string, topicId: string, state: string) => http.put<Envelope<MeetingDetail>>(`${pack(packId)}/topics/${id(topicId)}`, { state })
export const orderMeetingTopics = (packId: string, topicIds: string[]) => http.put<Envelope<MeetingDetail>>(`${pack(packId)}/topic-order`, { topicIds })
