import { http } from '../auth/instance'
import type { Envelope, LeasingFindingReviewRequest, LeasingPlanRequest, LateOpening, ManagerMeasures, ManagerRecovery } from './types'

/** The leasing manager's pages. The person is the token; the server limits every record to their assigned properties, and every write answers with the refreshed recovery read. */
const ROOT = '/leasing/team/manage'
const id = encodeURIComponent
type Recovery = Envelope<ManagerRecovery>

export const getManagerMeasures = (propertyId: string, extraPlaces: number, signal?: AbortSignal) => {
  const q = new URLSearchParams()
  if (propertyId) q.set('propertyId', propertyId)
  if (extraPlaces) q.set('extraPlaces', String(extraPlaces))
  const query = q.toString()
  return http.get<Envelope<ManagerMeasures>>(query ? `${ROOT}/measures?${query}` : `${ROOT}/measures`, { signal })
}
export const getLateOpenings = (signal?: AbortSignal) => http.get<Envelope<LateOpening[]>>(`${ROOT}/late-openings`, { signal })
export const getManagerRecovery = (signal?: AbortSignal) => http.get<Recovery>(`${ROOT}/recovery`, { signal })
export const reviewFinding = (findingId: string, body: LeasingFindingReviewRequest) => http.post<Recovery>(`${ROOT}/findings/${id(findingId)}/review`, body)
export const addRecoveryPlan = (body: LeasingPlanRequest) => http.post<Recovery>(`${ROOT}/plans`, body)
export const setMilestone = (planId: string, milestoneId: string, done: boolean) => http.post<Recovery>(`${ROOT}/plans/${id(planId)}/milestones/${id(milestoneId)}`, { done })
export const addPlanCheck = (planId: string, note: string | null) => http.post<Recovery>(`${ROOT}/plans/${id(planId)}/checks`, { note })
export const closePlan = (planId: string, status: 'COMPLETED' | 'CANCELLED') => http.post<Recovery>(`${ROOT}/plans/${id(planId)}/status`, { status })
export const draftBrief = () => http.post<Recovery>(`${ROOT}/briefs`, {})
export const approveBrief = (briefId: string) => http.post<Recovery>(`${ROOT}/briefs/${id(briefId)}/approve`, {})
