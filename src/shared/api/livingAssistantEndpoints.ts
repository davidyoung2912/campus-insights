import { http } from '../auth/instance'
import type {
  AddAssistantAnnouncementRequest, AddAssistantConcernRequest, AddAssistantHandoffRequest, AddAssistantInspectionRequest, AssistantShiftRequestRequest, AssistantWorkspace, Envelope, EventCheckIn,
  SetAssistantEventStepRequest,
} from './types'

/** The community assistant's pages (LVP5). The property is the token's own appointment. Every write answers with the refreshed workspace. */
const BASE = '/living/team/assistant'
type Workspace = Envelope<AssistantWorkspace>
const id = encodeURIComponent

export const getAssistantWorkspace = (signal?: AbortSignal) => http.get<Workspace>(`${BASE}/workspace`, { signal })
export const acknowledgeAssistantShift = (shiftId: string) => http.post<Workspace>(`${BASE}/shifts/${id(shiftId)}/acknowledge`, undefined)
export const requestAssistantShiftChange = (shiftId: string, body: AssistantShiftRequestRequest) => http.post<Workspace>(`${BASE}/shifts/${id(shiftId)}/requests`, body)
export const completeAssistantDutyStep = (dutyId: string, stepId: string) => http.post<Workspace>(`${BASE}/duties/${id(dutyId)}/steps/${id(stepId)}/done`, undefined)
export const completeAssistantDuty = (dutyId: string, evidenceReference: string | null) => http.post<Workspace>(`${BASE}/duties/${id(dutyId)}/complete`, { evidenceReference })
export const escalateAssistantDuty = (dutyId: string, note: string) => http.post<Workspace>(`${BASE}/duties/${id(dutyId)}/escalate`, { note })
export const setAssistantEventStep = (eventId: string, stepCode: string, body: SetAssistantEventStepRequest) => http.put<Workspace>(`${BASE}/events/${id(eventId)}/steps/${id(stepCode)}`, body)
export const newAssistantCheckInCode = (eventId: string) => http.post<Workspace>(`${BASE}/events/${id(eventId)}/code`, undefined)
export const addAssistantInspection = (body: AddAssistantInspectionRequest) => http.post<Workspace>(`${BASE}/inspections`, body)
export const addAssistantAnnouncement = (body: AddAssistantAnnouncementRequest) => http.post<Workspace>(`${BASE}/announcements`, body)
export const addAssistantConcern = (body: AddAssistantConcernRequest) => http.post<Workspace>(`${BASE}/concerns`, body)
export const addAssistantHandoff = (body: AddAssistantHandoffRequest) => http.post<Workspace>(`${BASE}/handoffs`, body)
export const acknowledgeAssistantHandoff = (handoffId: string) => http.post<Workspace>(`${BASE}/handoffs/${id(handoffId)}/acknowledge`, undefined)
/** The resident's own check-in to an event, with the code staff show there. */
export const checkInLivingEvent = (eventId: string, code: string) => http.post<Envelope<EventCheckIn>>(`/living/community/events/${id(eventId)}/check-in`, { code })
