import { http } from '../auth/instance'
import type { Envelope, LeasingFunnelWorkData, ProspectFunnelData } from './types'

/** The Campus Leasing funnel for the property team: measures over the properties the person may see. Read only. */
export const getProspectFunnel = (signal?: AbortSignal) => http.get<Envelope<ProspectFunnelData>>('/analytics/leasing/prospect-funnel', { signal })

/** New leads and booked tours waiting for a person. Needs LEASING.MANAGE. */
export const getFunnelWork = (signal?: AbortSignal) => http.get<Envelope<LeasingFunnelWorkData>>('/leasing/funnel/work', { signal })

/** Marks a new lead contacted (addressed by public id). Answers the refreshed waiting list. */
export const markLeadContacted = (leadId: string) => http.post<Envelope<LeasingFunnelWorkData>>(`/leasing/funnel/leads/${encodeURIComponent(leadId)}/contacted`, undefined)

/** Marks a new prospect question answered (addressed by public id). Answers the refreshed waiting list. */
export const markQuestionAnswered = (questionId: string) => http.post<Envelope<LeasingFunnelWorkData>>(`/leasing/funnel/questions/${encodeURIComponent(questionId)}/answered`, undefined)

/** Records ATTENDED or NO_SHOW for a booked tour (addressed by public id). Answers the refreshed waiting list. */
export const recordTourOutcome = (bookingId: string, outcome: 'ATTENDED' | 'NO_SHOW') =>
  http.post<Envelope<LeasingFunnelWorkData>>(`/leasing/funnel/tours/${encodeURIComponent(bookingId)}/outcome`, { outcome })
