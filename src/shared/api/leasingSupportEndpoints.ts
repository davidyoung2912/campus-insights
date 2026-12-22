import { http } from '../auth/instance'
import type { CallbackRequest, CostEstimate, CreateShareRequest, Envelope, ProspectShareList, SupporterHome, SupporterPartyRequest, SupportProperty } from './types'

/** Family sharing. There is no person identifier: "me" is whoever the token says. A share and a property are addressed by public id. Every write answers with the refreshed page. */
const MINE = '/leasing/me/shares'
const SUPPORT = '/leasing/support'
type Shares = Envelope<ProspectShareList>
type Home = Envelope<SupporterHome>
const id = encodeURIComponent

export const listLeasingShares = (signal?: AbortSignal) => http.get<Shares>(MINE, { signal })
export const createLeasingShare = (body: CreateShareRequest) => http.post<Shares>(MINE, body)
export const saveLeasingShareNotes = (shareId: string, tourNotes: string) => http.put<Shares>(`${MINE}/${id(shareId)}/notes`, { tourNotes })
export const revokeLeasingShare = (shareId: string) => http.post<Shares>(`${MINE}/${id(shareId)}/revoke`, undefined)
export const revokeAllLeasingShares = () => http.post<Shares>(`${MINE}/revoke-all`, undefined)
export const confirmLeasingFamily = (shareId: string) => http.post<Shares>(`${MINE}/${id(shareId)}/family`, { confirm: true })

export const getLeasingSupport = (signal?: AbortSignal) => http.get<Home>(SUPPORT, { signal })
export const saveSupporterParty = (shareId: string, body: SupporterPartyRequest) => http.put<Home>(`${SUPPORT}/shares/${id(shareId)}/party`, body)
export const askLeasingCallback = (body: CallbackRequest) => http.post<Home>(`${SUPPORT}/callbacks`, body)
export const saveSupporterPreferences = (categories: string[], channel: string) => http.put<Home>(`${SUPPORT}/preferences`, { categories, channel })
export const getSupportProperty = (propertyId: string, signal?: AbortSignal) => http.get<Envelope<SupportProperty>>(`${SUPPORT}/properties/${id(propertyId)}`, { signal })
export const estimateLeasingCosts = (propertyId: string, planCode: string, months: number, parking: boolean, pet: boolean, signal?: AbortSignal) =>
  http.get<Envelope<CostEstimate>>(`${SUPPORT}/properties/${id(propertyId)}/costs?planCode=${id(planCode)}&months=${months}&parking=${parking}&pet=${pet}`, { signal })
