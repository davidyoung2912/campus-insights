import { http } from '../auth/instance'
import type { CrewConditionCheckRequest, CrewConditionData, Envelope, FieldCheckRequest, FieldChecksData } from './types'

export const getFieldChecks = (propertyId: string | undefined, signal?: AbortSignal) => http.get<Envelope<FieldChecksData>>('/field-checks', { query: { propertyId }, signal })
export const recordFieldCheck = (body: FieldCheckRequest) => http.post<Envelope<FieldChecksData>>('/field-checks', body)

const crew = (jobId: string) => `/crew/jobs/${encodeURIComponent(jobId)}/field/condition-checks`
export const getCrewConditionChecks = (jobId: string, relationshipId: string | undefined, signal?: AbortSignal) => http.get<Envelope<CrewConditionData>>(crew(jobId), { query: { relationshipId }, signal })
export const recordCrewConditionCheck = (jobId: string, relationshipId: string | undefined, body: CrewConditionCheckRequest) => http.post<Envelope<CrewConditionData>>(crew(jobId), body, { query: { relationshipId } })
