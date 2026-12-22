import { http } from '../auth/instance'
import type { Envelope, IncidentDeclareRequest, IncidentDetail, IncidentList, IncidentReportRequest, IncidentReviewRequest, IncidentStatusList, ResidentNoticeList, ResidentNoticeRequest } from './types'

/** Incident command and resident notices (collaboration C6). The Living team has its own routes: one audience to an endpoint. */
const id = encodeURIComponent
const one = (incidentId: string) => `/incidents/${id(incidentId)}`
type Detail = Envelope<IncidentDetail>

export const listIncidents = (base: '' | '/living/team', signal?: AbortSignal) => http.get<Envelope<IncidentList>>(`${base}/incidents`, { signal })
export const getIncident = (incidentId: string, signal?: AbortSignal) => http.get<Detail>(one(incidentId), { signal })
export const declareIncident = (body: IncidentDeclareRequest) => http.post<Detail>('/incidents', body)
export const logIncident = (incidentId: string, text: string) => http.post<Detail>(`${one(incidentId)}/log`, { text })
export const addIncidentTask = (incidentId: string, role: string, title: string) => http.post<Detail>(`${one(incidentId)}/tasks`, { role, title })
export const tickIncidentTask = (incidentId: string, taskId: string, done: boolean) => http.put<Detail>(`${one(incidentId)}/tasks/${id(taskId)}`, { done })
export const reportIncident = (incidentId: string, body: IncidentReportRequest) => http.post<Detail>(`${one(incidentId)}/reports`, body)
export const offerIncidentRole = (incidentId: string, role: string, userId: string) => http.post<Detail>(`${one(incidentId)}/roles/${id(role)}/offer`, { userId })
export const acceptIncidentRole = (incidentId: string, role: string) => http.post<Detail>(`${one(incidentId)}/roles/${id(role)}/accept`, {})
export const answerIncidentCheck = (incidentId: string) => http.post<Detail>(`${one(incidentId)}/safe`, {})
export const answerLivingIncidentCheck = (incidentId: string) => http.post<Detail>(`/living/team${one(incidentId)}/safe`, {})
export const writeIncidentStatus = (incidentId: string, text: string) => http.put<Detail>(`${one(incidentId)}/status`, { text })
export const approveIncidentStatus = (incidentId: string) => http.post<Detail>(`${one(incidentId)}/status/approve`, {})
export const setIncidentSeverity = (incidentId: string, severity: string) => http.post<Detail>(`${one(incidentId)}/severity`, { severity })
export const standDownIncident = (incidentId: string) => http.post<Detail>(`${one(incidentId)}/stand-down`, {})
export const reviewIncident = (incidentId: string, body: IncidentReviewRequest) => http.post<Detail>(`${one(incidentId)}/review`, body)

export type StatusSource = '/incidents/status' | '/living/team/incidents/status' | '/living/incident-status'
export const listIncidentStatus = (source: StatusSource, signal?: AbortSignal) => http.get<Envelope<IncidentStatusList>>(source, { signal })

export type NoticeBase = '/resident-notices' | '/living/team/notices'
type Notices = Envelope<ResidentNoticeList>
export const listResidentNotices = (base: NoticeBase, signal?: AbortSignal) => http.get<Notices>(base, { signal })
export const writeResidentNotice = (base: NoticeBase, body: ResidentNoticeRequest) => http.post<Notices>(base, body)
export const decideResidentNotice = (base: NoticeBase, noticeId: string, approve: boolean) => http.post<Notices>(`${base}/${id(noticeId)}/decision`, { approve })
export const withdrawResidentNotice = (base: NoticeBase, noticeId: string) => http.post<Notices>(`${base}/${id(noticeId)}/withdraw`, {})
