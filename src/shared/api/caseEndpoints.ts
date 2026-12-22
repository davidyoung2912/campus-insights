import { http } from '../auth/instance'
import type { BlockerAddRequest, BlockerList, CaseCreateRequest, CaseDetail, CaseLinkData, CaseLinkRequest, CaseOptions, CaseParticipantRequest, CaseStageRequest, CaseSummary, CaseUpdateRequest, Envelope, FigureAskRequest, FigureQuestions } from './types'

/** Cases, blockers and questions on figures (collaboration C3). */
const id = encodeURIComponent
const query = (params: Record<string, string | undefined>) => {
  const q = Object.entries(params).filter((e): e is [string, string] => !!e[1]).map(([k, v]) => `${k}=${id(v)}`).join('&')
  return q ? `?${q}` : ''
}

export const listCases = (params: { state?: 'closed'; propertyId?: string; subjectType?: string; subjectId?: string }, signal?: AbortSignal) =>
  http.get<Envelope<CaseSummary[]>>(`/cases${query(params)}`, { signal })
export const getCaseOptions = (signal?: AbortSignal) => http.get<Envelope<CaseOptions>>('/cases/options', { signal })
export const getCase = (caseId: string, signal?: AbortSignal) => http.get<Envelope<CaseDetail>>(`/cases/${id(caseId)}`, { signal })
export const getCaseLinkable = (caseId: string, signal?: AbortSignal) => http.get<Envelope<CaseLinkData[]>>(`/cases/${id(caseId)}/linkable`, { signal })
export const createCase = (body: CaseCreateRequest) => http.post<Envelope<CaseDetail>>('/cases', body)
export const updateCase = (caseId: string, body: CaseUpdateRequest) => http.put<Envelope<CaseDetail>>(`/cases/${id(caseId)}`, body)
export const moveCaseStage = (caseId: string, body: CaseStageRequest) => http.post<Envelope<CaseDetail>>(`/cases/${id(caseId)}/stage`, body)
export const offerCaseLead = (caseId: string, userId: string) => http.post<Envelope<CaseDetail>>(`/cases/${id(caseId)}/lead`, { userId })
export const acceptCaseLead = (caseId: string) => http.post<Envelope<CaseDetail>>(`/cases/${id(caseId)}/lead/accept`, {})
export const returnCaseLead = (caseId: string, reason: string) => http.post<Envelope<CaseDetail>>(`/cases/${id(caseId)}/lead/return`, { reason })
export const addCaseLink = (caseId: string, body: CaseLinkRequest) => http.post<Envelope<CaseDetail>>(`/cases/${id(caseId)}/links`, body)
export const removeCaseLink = (caseId: string, subjectType: string, subjectId: string) => http.delete<Envelope<CaseDetail>>(`/cases/${id(caseId)}/links/${id(subjectType)}/${id(subjectId)}`)
export const addCaseParticipant = (caseId: string, body: CaseParticipantRequest) => http.post<Envelope<CaseDetail>>(`/cases/${id(caseId)}/participants`, body)
export const removeCaseParticipant = (caseId: string, userId: string) => http.delete<Envelope<CaseDetail>>(`/cases/${id(caseId)}/participants/${id(userId)}`)

export const getBlockers = (itemType: 'ACTION' | 'CASE', itemId: string, signal?: AbortSignal) => http.get<Envelope<BlockerList>>(`/blockers${query({ itemType, itemId })}`, { signal })
export const addBlocker = (body: BlockerAddRequest) => http.post<Envelope<BlockerList>>('/blockers', body)
export const clearBlocker = (blockerId: string) => http.post<void>(`/blockers/${id(blockerId)}/clear`, {})

export const getFigureQuestions = (propertyId: string, anchorKind: string, anchorCode: string, signal?: AbortSignal) =>
  http.get<Envelope<FigureQuestions>>(`/figure-questions${query({ propertyId, anchorKind, anchorCode })}`, { signal })
export const askFigureQuestion = (body: FigureAskRequest) => http.post<Envelope<FigureQuestions>>('/figure-questions', body)
export const answerFigureQuestion = (questionId: string, text: string) => http.put<void>(`/figure-questions/${id(questionId)}/answer`, { text })
