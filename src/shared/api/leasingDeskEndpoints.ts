import { http } from '../auth/instance'
import type {
  DeskActivity, DeskBookTourRequest, DeskEscalationList, DeskHandleRequest, DeskInbox, DeskInteractionRequest, DeskLeadCard, DeskMatchRequest, DeskNextStepRequest, DeskOwnerRequest, DeskQualityData,
  DeskShareCard, DeskShareRequest, DeskStepDoneRequest, DeskTourBoard, DeskTourChangeRequest, Envelope,
} from './types'

/** The leasing consultant's work. The person is the token; the server limits every record to their assigned properties. A lead, a tour and a hand-off are addressed by public id. */
const TEAM = '/leasing/team'
const id = encodeURIComponent
const lead = (leadId: string) => `${TEAM}/leads/${id(leadId)}`
type Card = Envelope<DeskLeadCard>
type Tours = Envelope<DeskTourBoard>

export const listDeskLeads = (signal?: AbortSignal) => http.get<Envelope<DeskInbox>>(`${TEAM}/leads`, { signal })
export const getDeskLead = (leadId: string, signal?: AbortSignal) => http.get<Card>(lead(leadId), { signal })
export const setDeskOwner = (leadId: string, body: DeskOwnerRequest) => http.post<Card>(`${lead(leadId)}/owner`, body)
export const reviewDeskMatch = (leadId: string, body: DeskMatchRequest) => http.post<Card>(`${lead(leadId)}/match`, body)
export const recordDeskContact = (leadId: string, body: DeskInteractionRequest) => http.post<Card>(`${lead(leadId)}/interactions`, body)
export const setDeskNextStep = (leadId: string, body: DeskNextStepRequest) => http.put<Card>(`${lead(leadId)}/next-step`, body)
export const finishDeskNextStep = (leadId: string, body: DeskStepDoneRequest) => http.post<Card>(`${lead(leadId)}/next-step/done`, body)
export const getDeskShareCard = (leadId: string, planCode: string, signal?: AbortSignal) => http.get<Envelope<DeskShareCard>>(`${lead(leadId)}/share-card?planCode=${id(planCode)}`, { signal })
export const shareDeskCard = (leadId: string, body: DeskShareRequest) => http.post<Card>(`${lead(leadId)}/share-card`, body)
export const listDeskTours = (signal?: AbortSignal) => http.get<Tours>(`${TEAM}/tours`, { signal })
export const bookDeskTour = (leadId: string, body: DeskBookTourRequest) => http.post<Tours>(`${lead(leadId)}/tours`, body)
export const changeDeskTour = (bookingId: string, body: DeskTourChangeRequest) => http.post<Tours>(`${TEAM}/tours/${id(bookingId)}/change`, body)
export const listDeskEscalations = (signal?: AbortSignal) => http.get<Envelope<DeskEscalationList>>(`${TEAM}/escalations`, { signal })
export const handleDeskEscalation = (escalationId: string, body: DeskHandleRequest) => http.post<Envelope<DeskEscalationList>>(`${TEAM}/escalations/${id(escalationId)}/handle`, body)
export const getDeskActivity = (signal?: AbortSignal) => http.get<Envelope<DeskActivity>>(`${TEAM}/activity`, { signal })
export const getDeskQuality = (signal?: AbortSignal) => http.get<Envelope<DeskQualityData>>(`${TEAM}/quality`, { signal })
