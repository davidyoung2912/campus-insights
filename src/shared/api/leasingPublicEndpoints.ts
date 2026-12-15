import { http } from '../auth/instance'
import type { CreateLeasingLeadRequest, Envelope, LeadChallengeData, LeasingLeadReceipt, LeasingPropertyDetail, LeasingPublicList } from './types'

/** Campus Leasing's public pages need no sign-in: a prospect is not a person with an account. Nothing here is stored in the browser. */
export const listLeasingProperties = (signal?: AbortSignal) => http.get<Envelope<LeasingPublicList>>('/leasing/public/properties', { anonymous: true, signal })
export const getLeasingProperty = (propertyId: string, signal?: AbortSignal) =>
  http.get<Envelope<LeasingPropertyDetail>>(`/leasing/public/properties/${encodeURIComponent(propertyId)}`, { anonymous: true, signal })
export const getLeasingLeadChallenge = (signal?: AbortSignal) => http.get<Envelope<LeadChallengeData>>('/leasing/public/lead-challenge', { anonymous: true, signal })
export const createLeasingLead = (body: CreateLeasingLeadRequest) => http.post<Envelope<LeasingLeadReceipt>>('/leasing/public/leads', body, { anonymous: true })
