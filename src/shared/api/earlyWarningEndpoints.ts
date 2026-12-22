import { http } from '../auth/instance'
import type { TeamBase } from './coordinationEndpoints'
import type { Envelope, HeadsUpBoard, HeadsUpRequest, Horizon, KnockOnAlertData, KnockOnRuleData } from './types'

/** Early warning (collaboration C5). Heads-ups have a route per staff app: one audience to an endpoint. */
const id = encodeURIComponent

export const getHorizon = (days: number, signal?: AbortSignal) => http.get<Envelope<Horizon>>(`/early-warning/horizon?days=${days}`, { signal })
export const listKnockOnAlerts = (signal?: AbortSignal) => http.get<Envelope<KnockOnAlertData[]>>('/early-warning/knock-ons', { signal })
export const answerKnockOnAlert = (alertId: string, response: string) => http.post<Envelope<KnockOnAlertData[]>>(`/early-warning/knock-ons/${id(alertId)}/response`, { response })
export const listKnockOnRules = (signal?: AbortSignal) => http.get<Envelope<KnockOnRuleData[]>>('/early-warning/rules', { signal })
export const setKnockOnRule = (code: string, enabled: boolean) => http.put<Envelope<KnockOnRuleData[]>>(`/early-warning/rules/${id(code)}`, { enabled })
export const listHeadsUps = (base: TeamBase, signal?: AbortSignal) => http.get<Envelope<HeadsUpBoard>>(`${base}/heads-ups`, { signal })
export const raiseHeadsUp = (base: TeamBase, body: HeadsUpRequest) => http.post<Envelope<HeadsUpBoard>>(`${base}/heads-ups`, body)
export const closeHeadsUp = (base: TeamBase, headsUpId: string, outcome: string) => http.post<Envelope<HeadsUpBoard>>(`${base}/heads-ups/${id(headsUpId)}/close`, { outcome })
