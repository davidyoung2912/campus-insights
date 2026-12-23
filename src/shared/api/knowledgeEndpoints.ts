import { http } from '../auth/instance'
import type { CollaborationHealthData, Envelope, HandoverCreateRequest, HandoverDetail, HandoverItem, HandoverOptions, HandoverSummary, KnowledgeHit, KnowledgeList, KnowledgeNoteData, KnowledgeSaveRequest, RollOutCreateRequest, RollOutDetail, RollOutSummary, SavedCaseTemplate, SeenBeforeCase } from './types'

/** Handover, saved answers, roll-outs and collaboration health (collaboration C10). */
const id = encodeURIComponent
const query = (params: Record<string, string | undefined>) => {
  const q = Object.entries(params).filter((e): e is [string, string] => !!e[1]).map(([k, v]) => `${k}=${id(v)}`).join('&')
  return q ? `?${q}` : ''
}
const get = <T,>(path: string, signal?: AbortSignal) => http.get<Envelope<T>>(path, { signal })
const post = <T,>(path: string, body: unknown = {}) => http.post<Envelope<T>>(path, body)

export const listHandovers = (signal?: AbortSignal) => get<HandoverSummary[]>('/handovers', signal)
export const getHandoverOptions = (signal?: AbortSignal) => get<HandoverOptions>('/handovers/options', signal)
export const previewHandover = (params: { propertyId: string; dutyCode?: string; fromUserId?: string }, signal?: AbortSignal) => get<HandoverItem[]>(`/handovers/preview${query(params)}`, signal)
export const getHandover = (handoverId: string, signal?: AbortSignal) => get<HandoverDetail>(`/handovers/${id(handoverId)}`, signal)
export const offerHandover = (body: HandoverCreateRequest) => post<HandoverDetail>('/handovers', body)
export const answerHandover = (handoverId: string, accept: boolean, reason?: string) => post<HandoverDetail>(`/handovers/${id(handoverId)}/answer`, { accept, reason })
export const withdrawHandover = (handoverId: string) => post<HandoverDetail>(`/handovers/${id(handoverId)}/withdraw`)

export const listKnowledge = (params: { noteId?: string; playbookCode?: string; propertyId?: string }, signal?: AbortSignal) => get<KnowledgeList>(`/knowledge${query(params)}`, signal)
export const createKnowledge = (body: KnowledgeSaveRequest) => post<KnowledgeNoteData>('/knowledge', body)
export const updateKnowledge = (noteId: string, body: KnowledgeSaveRequest) => http.put<Envelope<KnowledgeNoteData>>(`/knowledge/${id(noteId)}`, body)
export const retireKnowledge = (noteId: string) => post<KnowledgeNoteData>(`/knowledge/${id(noteId)}/retire`)
export const findEarlierAnswers = (question: string, signal?: AbortSignal) => get<KnowledgeHit[]>(`/knowledge/earlier${query({ question })}`, signal)
export const searchKnowledge = (q: string, signal?: AbortSignal) => get<KnowledgeHit[]>(`/knowledge/search${query({ q })}`, signal)

export const listSeenBefore = (caseId: string, signal?: AbortSignal) => get<SeenBeforeCase[]>(`/cases/${id(caseId)}/seen-before`, signal)
export const listSavedCaseTemplates = (signal?: AbortSignal) => get<SavedCaseTemplate[]>('/case-templates/saved', signal)
export const proposeCaseTemplate = (caseId: string, label: string) => post<SavedCaseTemplate[]>(`/cases/${id(caseId)}/template`, { label })
export const decideCaseTemplate = (templateId: string, approve: boolean, reason?: string) => post<SavedCaseTemplate[]>(`/case-templates/saved/${id(templateId)}/decide`, { approve, reason })

export const listRollOuts = (signal?: AbortSignal) => get<RollOutSummary[]>('/roll-outs', signal)
export const getRollOut = (rollOutId: string, signal?: AbortSignal) => get<RollOutDetail>(`/roll-outs/${id(rollOutId)}`, signal)
export const createRollOut = (body: RollOutCreateRequest, key: string) => http.post<Envelope<RollOutDetail>>('/roll-outs', body, { headers: { 'Idempotency-Key': key } })

export const getCollaborationHealth = (days: number, signal?: AbortSignal) => get<CollaborationHealthData>(`/communications/health?days=${days}`, signal)
