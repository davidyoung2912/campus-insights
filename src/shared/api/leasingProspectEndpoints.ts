import { http } from '../auth/instance'
import type { ContactChoicesRequest, Envelope, ProspectData, VerificationStarted } from './types'

/** The signed-in prospect's own page. There is no person identifier: "me" is whoever the token says. A place and an application are addressed by public id. */
export const getLeasingProspect = (signal?: AbortSignal) => http.get<Envelope<ProspectData>>('/leasing/me/prospect', { signal })
export const startLeasingVerification = (channel: 'EMAIL' | 'PHONE', phone?: string) =>
  http.post<Envelope<VerificationStarted>>('/leasing/me/verification', { channel, phone: phone ?? null })
export const confirmLeasingVerification = (channel: 'EMAIL' | 'PHONE', code: string) => http.post<Envelope<ProspectData>>('/leasing/me/verification/confirm', { channel, code })
export const saveLeasingContact = (body: ContactChoicesRequest) => http.put<Envelope<ProspectData>>('/leasing/me/contact', body)
export const saveLeasingPlace = (propertyId: string) => http.put<Envelope<ProspectData>>(`/leasing/me/saved/${encodeURIComponent(propertyId)}`, undefined)
export const removeLeasingPlace = (propertyId: string) => http.delete<Envelope<ProspectData>>(`/leasing/me/saved/${encodeURIComponent(propertyId)}`)
export const handOffLeasingApplication = (propertyId: string | null) => http.post<Envelope<ProspectData>>('/leasing/me/application', { propertyId })
export const reportLeasingApplication = (applicationId: string, status: string) =>
  http.post<Envelope<ProspectData>>(`/leasing/me/application/${encodeURIComponent(applicationId)}/report`, { status })
