import { http } from '../auth/instance'
import type {
  ConnectAgreementsData, ConnectRoomData, ConnectAuditData, AddConnectCommentRequest, ReplyConnectCommentRequest, ConnectRelayStaffData, CreateConnectLinkRequest, RelayConnectNoticeRequest, ConnectObligationsData, ConnectStaffObligationsData, CreateConnectRecordRequest, ReturnConnectEvidenceRequest, SubmitConnectEvidenceRequest, ConnectPackagesData, ConnectPropertySummaryData, ConnectScorecardData, ConnectStaffPackagesData, CreateConnectPackageRequest, DecideConnectPackageRequest, Envelope,
} from './types'

/** The signed-in partner person's own organization and agreements. There is no organization identifier: it is whatever the person's own connect relationship says. relationshipId is a public id. */
export const getConnectAgreements = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<ConnectAgreementsData>>('/connect/agreements', { query: { relationshipId }, signal })

/** The read-only property summary under one of the person's own agreements (public id). Counts only; a small count comes back suppressed. */
export const getConnectPropertySummary = (agreementId: string, relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<ConnectPropertySummaryData>>(`/connect/agreements/${agreementId}/summary`, { query: { relationshipId }, signal })

/** The live scorecard under one of the person's own agreements: agreed measures with definitions, sources and refresh dates. A small value comes back hidden with a reason. */
export const getConnectScorecard = (agreementId: string, relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<ConnectScorecardData>>(`/connect/agreements/${agreementId}/scorecard`, { query: { relationshipId }, signal })

/** The approved reporting packages under one of the person's own agreements. Drafts and packages waiting for approval are never returned. */
export const getConnectPackages = (agreementId: string, relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<ConnectPackagesData>>(`/connect/agreements/${agreementId}/packages`, { query: { relationshipId }, signal })

/** Campus staff: the partner agreements in scope with their packages in any status. Every change answers the refreshed list. */
export const getStaffConnectPackages = (signal?: AbortSignal) => http.get<Envelope<ConnectStaffPackagesData>>('/connect/packages', { signal })
export const createConnectPackage = (body: CreateConnectPackageRequest) => http.post<Envelope<ConnectStaffPackagesData>>('/connect/packages', body)
export const submitConnectPackage = (packageId: string) => http.post<Envelope<ConnectStaffPackagesData>>(`/connect/packages/${packageId}/submit`)
export const approveConnectPackage = (packageId: string, body: DecideConnectPackageRequest = {}) => http.post<Envelope<ConnectStaffPackagesData>>(`/connect/packages/${packageId}/approve`, body)
export const rejectConnectPackage = (packageId: string, body: DecideConnectPackageRequest = {}) => http.post<Envelope<ConnectStaffPackagesData>>(`/connect/packages/${packageId}/reject`, body)

/** The register, calendar and shared records under one of the person's own agreements (CON4). The obligation is named by its business code. */
export const getConnectObligations = (agreementId: string, relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<ConnectObligationsData>>(`/connect/agreements/${agreementId}/obligations`, { query: { relationshipId }, signal })
export const submitConnectEvidence = (agreementId: string, obligationCode: string, body: SubmitConnectEvidenceRequest, relationshipId?: string) =>
  http.post<Envelope<ConnectObligationsData>>(`/connect/agreements/${agreementId}/obligations/${encodeURIComponent(obligationCode)}/evidence`, body, { query: { relationshipId } })

/** Campus staff: the registers of the partner agreements they reach, evidence review and shared records. */
export const getStaffConnectObligations = (signal?: AbortSignal) => http.get<Envelope<ConnectStaffObligationsData>>('/connect/obligations', { signal })
export const acceptConnectEvidence = (evidenceId: string) => http.post<Envelope<ConnectStaffObligationsData>>(`/connect/evidence/${evidenceId}/accept`)
export const returnConnectEvidence = (evidenceId: string, body: ReturnConnectEvidenceRequest) => http.post<Envelope<ConnectStaffObligationsData>>(`/connect/evidence/${evidenceId}/return`, body)
export const createConnectRecord = (body: CreateConnectRecordRequest) => http.post<Envelope<ConnectStaffObligationsData>>('/connect/records', body)
export const completeConnectRecord = (recordId: string) => http.post<Envelope<ConnectStaffObligationsData>>(`/connect/records/${recordId}/done`)

/** Campus staff: links and relayed emergency notices under the partner agreements they reach (CON5). Every change answers the refreshed list. A link needs a second person's approval before residents see it. */
export const getStaffConnectRelay = (signal?: AbortSignal) => http.get<Envelope<ConnectRelayStaffData>>('/connect/relay', { signal })
export const createConnectLink = (body: CreateConnectLinkRequest) => http.post<Envelope<ConnectRelayStaffData>>('/connect/links', body)
export const approveConnectLink = (linkId: string) => http.post<Envelope<ConnectRelayStaffData>>(`/connect/links/${linkId}/approve`)
export const withdrawConnectLink = (linkId: string) => http.post<Envelope<ConnectRelayStaffData>>(`/connect/links/${linkId}/withdraw`)
export const relayConnectNotice = (body: RelayConnectNoticeRequest) => http.post<Envelope<ConnectRelayStaffData>>('/connect/notices', body)
export const clearConnectNotice = (noticeId: string) => http.post<Envelope<ConnectRelayStaffData>>(`/connect/notices/${noticeId}/clear`)

/** The evidence room of one of the person's own agreements (CON6): approved packages with comments, and accepted evidence. Opening it is recorded by role and time. */
export const getConnectEvidenceRoom = (agreementId: string, relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<ConnectRoomData>>(`/connect/agreements/${agreementId}/evidence-room`, { query: { relationshipId }, signal })
export const addConnectComment = (agreementId: string, packageId: string, body: AddConnectCommentRequest, relationshipId?: string) =>
  http.post<Envelope<ConnectRoomData>>(`/connect/agreements/${agreementId}/packages/${packageId}/comments`, body, { query: { relationshipId } })

/** Campus staff: review standing, publications, comments waiting for a reply and the access trail of the partner agreements they reach. */
export const getConnectAudit = (signal?: AbortSignal) => http.get<Envelope<ConnectAuditData>>('/connect/audit', { signal })
export const replyConnectComment = (commentId: string, body: ReplyConnectCommentRequest) => http.post<Envelope<ConnectAuditData>>(`/connect/comments/${commentId}/reply`, body)
/** The platform administrator records an agreement's periodic access review (CON1 route, used from the audit panel). */
export const recordConnectAgreementReview = (agreementId: string) => http.post<Envelope<unknown>>(`/admin/connect/agreements/${agreementId}/review`)
