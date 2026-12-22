import { http } from '../auth/instance'
import type {
  AcceptPartyInvitationRequest, AcceptPartyInvitationResult, ApplicantWorkspace, ApplicationDetailsRequest, CreatedPartyInvitation, Envelope, PartyInvitationPreview, PartyWorkspace,
} from './types'

/** The applicant's own workspace. There is no person identifier: "me" is whoever the token says. A document is addressed by public id. Every write answers with the refreshed workspace. */
const BASE = '/leasing/me/application-workspace'
type Workspace = Envelope<ApplicantWorkspace>

export const getApplicantWorkspace = (signal?: AbortSignal) => http.get<Workspace>(BASE, { signal })
export const saveApplicationDetails = (body: ApplicationDetailsRequest) => http.put<Workspace>(`${BASE}/details`, body)
export const startIdentityCheck = () => http.post<Workspace>(`${BASE}/identity/start`, undefined)
export const reportIdentity = (state: string) => http.post<Workspace>(`${BASE}/identity/report`, { state })
export const sendApplicationDocument = (requirementCode: string, sampleCode: string) => http.post<Workspace>(`${BASE}/documents`, { requirementCode, sampleCode })
export const reviewApplicationDocument = (documentId: string, outcome: string, reasonCode: string | null) =>
  http.post<Workspace>(`${BASE}/documents/${encodeURIComponent(documentId)}/report`, { outcome, reasonCode })
export const submitApplication = () => http.post<Workspace>(`${BASE}/submit`, undefined)
export const reportApplicationStatus = (status: string) => http.post<Workspace>(`${BASE}/report`, { status })
export const askAboutApplication = (topic: string, note: string | null) => http.post<Workspace>(`${BASE}/questions`, { topic, note })

export const inviteApplicationParty = (kind: string, email: string) => http.post<Envelope<CreatedPartyInvitation>>(`${BASE}/parties`, { kind, email })
export const removeApplicationParty = (partyId: string) => http.post<Workspace>(`${BASE}/parties/${encodeURIComponent(partyId)}/revoke`, undefined)
export const payApplicationFee = (feeCode: string) => http.post<Workspace>(`${BASE}/fees/${encodeURIComponent(feeCode)}/pay`, undefined)
export const reportApplicantSignature = (outcome: string) => http.post<Workspace>(`${BASE}/signature/report`, { outcome })

/** A co-applicant's or guarantor's own part. */
const PARTY = '/leasing/me/party-workspace'
type Party = Envelope<PartyWorkspace>

export const getPartyWorkspace = (signal?: AbortSignal) => http.get<Party>(PARTY, { signal })
export const startPartyIdentity = () => http.post<Party>(`${PARTY}/identity/start`, undefined)
export const reportPartyIdentity = (state: string) => http.post<Party>(`${PARTY}/identity/report`, { state })
export const savePartyDetails = (applicantType: string) => http.put<Party>(`${PARTY}/details`, { applicantType })
export const sendPartyDocument = (requirementCode: string, sampleCode: string) => http.post<Party>(`${PARTY}/documents`, { requirementCode, sampleCode })
export const reviewPartyDocument = (documentId: string, outcome: string, reasonCode: string | null) =>
  http.post<Party>(`${PARTY}/documents/${encodeURIComponent(documentId)}/report`, { outcome, reasonCode })
export const reportPartySignature = (outcome: string) => http.post<Party>(`${PARTY}/signature/report`, { outcome })

/** The invitee's two calls are anonymous: the token in the address is the only thing that opens one invitation. */
export const getPartyInvitation = (token: string, signal?: AbortSignal) =>
  http.get<Envelope<PartyInvitationPreview>>(`/leasing/invitations/${encodeURIComponent(token)}`, { anonymous: true, signal })
export const acceptPartyInvitation = (token: string, body: AcceptPartyInvitationRequest) =>
  http.post<Envelope<AcceptPartyInvitationResult>>(`/leasing/invitations/${encodeURIComponent(token)}/accept`, body, { anonymous: true })
