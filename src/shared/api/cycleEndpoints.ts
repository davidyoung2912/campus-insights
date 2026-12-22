import { http } from '../auth/instance'
import type { CommentaryBoard, CommentaryRequest, CycleBoard, CycleList, CycleStepAddRequest, Envelope, PackBlockList } from './types'

/** Operating cycles and write-once commentary (collaboration C7). */
const id = encodeURIComponent

export const listCycles = (signal?: AbortSignal) => http.get<Envelope<CycleList>>('/cycles', { signal })
export const getCycle = (cycleId: string, signal?: AbortSignal) => http.get<Envelope<CycleBoard>>(`/cycles/${id(cycleId)}`, { signal })
export const startCycle = (templateCode: string, periodStart: string) => http.post<Envelope<CycleBoard>>('/cycles', { templateCode, periodStart })
export const completeCycleStep = (cycleId: string, stepId: string, note?: string) => http.post<Envelope<CycleBoard>>(`/cycles/${id(cycleId)}/steps/${id(stepId)}/complete`, { note })
export const changeCycleTemplateStep = (templateCode: string, stepCode: string, dueDay: number) => http.put<Envelope<CycleList>>(`/cycle-templates/${id(templateCode)}/steps/${id(stepCode)}`, { dueDay })
export const addCycleTemplateStep = (templateCode: string, body: CycleStepAddRequest) => http.post<Envelope<CycleList>>(`/cycle-templates/${id(templateCode)}/steps`, body)

export const getCommentary = (period: string | undefined, signal?: AbortSignal) => http.get<Envelope<CommentaryBoard>>(`/commentary${period ? `?period=${id(period)}` : ''}`, { signal })
export const saveCommentary = (body: CommentaryRequest) => http.put<Envelope<CommentaryBoard>>('/commentary', body)
export const moveCommentary = (commentaryId: string, step: 'submit' | 'review' | 'lock') => http.post<Envelope<CommentaryBoard>>(`/commentary/${id(commentaryId)}/${step}`, {})
export const returnCommentary = (commentaryId: string, question: string) => http.post<Envelope<CommentaryBoard>>(`/commentary/${id(commentaryId)}/return`, { question })

const packPath = (agreementId: string, packId: string) => `/partnerships/${id(agreementId)}/packs/${id(packId)}/commentary`
export const listPackCommentary = (agreementId: string, packId: string, signal?: AbortSignal) => http.get<Envelope<PackBlockList>>(packPath(agreementId, packId), { signal })
export const choosePackCommentary = (agreementId: string, packId: string, blockIds: string[]) => http.put<Envelope<PackBlockList>>(packPath(agreementId, packId), { blockIds })
