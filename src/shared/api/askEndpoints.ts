import { http } from '../auth/instance'
import type { Envelope, CreateAskRequest, CreateGroupEnquiryRequest, ResidentAsksData } from './types'

/** What residents, prospects and the leasing desk put to the office (industry expansion V2l). */
export const getLivingAsks = (signal?: AbortSignal) => http.get<Envelope<ResidentAsksData>>('/living/asks', { signal })
export const createLivingAsk = (body: CreateAskRequest) => http.post<Envelope<ResidentAsksData>>('/living/asks', body)
export const createGroupEnquiry = (body: CreateGroupEnquiryRequest) => http.post<void>('/leasing/me/group-enquiry', body)
export const recordLostLead = (leadId: string, reason: string) => http.post<void>(`/leasing/team/leads/${encodeURIComponent(leadId)}/lost`, { reason })
