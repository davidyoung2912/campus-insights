import { http } from '../auth/instance'
import type { Envelope, LeasingCampaignRequest, LeasingContentRequest, LeasingExperimentRequest, LeasingLandingRequest, MarketingWorkspace } from './types'

/** The marketing manager's pages. The person is the token; the server limits every record to their assigned properties, and every write answers with the refreshed workspace. */
const ROOT = '/leasing/team/marketing'
const id = encodeURIComponent
type Workspace = Envelope<MarketingWorkspace>

export const getMarketing = (signal?: AbortSignal) => http.get<Workspace>(ROOT, { signal })
export const addContent = (body: LeasingContentRequest) => http.post<Workspace>(`${ROOT}/content`, body)
export const stepContent = (versionId: string, step: 'submit' | 'publish' | 'retire') => http.post<Workspace>(`${ROOT}/content/${id(versionId)}/${step}`, {})
export const addCampaign = (body: LeasingCampaignRequest) => http.post<Workspace>(`${ROOT}/campaigns`, body)
export const mapSource = (code: string, campaignId: string) => http.post<Workspace>(`${ROOT}/sources`, { code, campaignId })
export const addLanding = (campaignId: string, body: LeasingLandingRequest) => http.post<Workspace>(`${ROOT}/campaigns/${id(campaignId)}/landing`, body)
export const stepLanding = (pageId: string, step: 'submit' | 'publish' | 'retire') => http.post<Workspace>(`${ROOT}/landing/${id(pageId)}/${step}`, {})
export const addExperiment = (campaignId: string, body: LeasingExperimentRequest) => http.post<Workspace>(`${ROOT}/campaigns/${id(campaignId)}/experiments`, body)
export const stepExperiment = (experimentId: string, step: 'start' | 'end') => http.post<Workspace>(`${ROOT}/experiments/${id(experimentId)}/${step}`, {})
export const replyFeedback = (feedbackId: string, reply: string) => http.post<Workspace>(`${ROOT}/feedback/${id(feedbackId)}/reply`, { reply })
export const sendPromotion = (campaignId: string) => http.post<Workspace>(`${ROOT}/campaigns/${id(campaignId)}/send`, {})
export const draftPack = (periodStart: string, periodEnd: string) => http.post<Workspace>(`${ROOT}/packs`, { periodStart: periodStart || null, periodEnd: periodEnd || null })
export const stepPack = (packId: string, step: 'submit' | 'approve') => http.post<Workspace>(`${ROOT}/packs/${id(packId)}/${step}`, {})
