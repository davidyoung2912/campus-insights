import { http } from '../auth/instance'
import type { CrewBatchesData, CrewBatchesPropertyData, CrewCompanyData, CrewFieldData, CrewJobsData, CrewPerformanceData, CrewReviewQueueData, Envelope } from './types'

/** The signed-in vendor person's own company. There is no company identifier: it is whatever the person's own crew relationship says. relationshipId is a public id. */
export const getCrewCompany = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<CrewCompanyData>>('/crew/company', { query: { relationshipId }, signal })
/** The jobs offered to the person's own company, as far as their role may see them. Jobs are addressed by public id; relationshipId is a public id. */
export const getCrewJobs = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<CrewJobsData>>('/crew/jobs', { query: { relationshipId }, signal })

const job = (jobId: string, action: string) => `/crew/jobs/${encodeURIComponent(jobId)}/${action}`

export const acceptCrewJob = (jobId: string, relationshipId?: string) =>
  http.post<Envelope<CrewJobsData>>(job(jobId, 'accept'), undefined, { query: { relationshipId } })

export const declineCrewJob = (jobId: string, reasonCode: string, relationshipId?: string) =>
  http.post<Envelope<CrewJobsData>>(job(jobId, 'decline'), { reasonCode }, { query: { relationshipId } })

export const assignCrewJob = (jobId: string, workerId: string, relationshipId?: string) =>
  http.post<Envelope<CrewJobsData>>(job(jobId, 'assign'), { workerId }, { query: { relationshipId } })

export const askCrewJob = (jobId: string, topic: string, note: string | null, relationshipId?: string) =>
  http.post<Envelope<CrewJobsData>>(job(jobId, 'questions'), { topic, note }, { query: { relationshipId } })
export const addCrewUnitRecord = (jobId: string, kind: string, note: string, relationshipId?: string) =>
  http.post<void>(job(jobId, 'unit-records'), { kind, note }, { query: { relationshipId } })

const field = (jobId: string, action = '') => `/crew/jobs/${encodeURIComponent(jobId)}/field${action}`

/** The work on site for one job. Every change below answers with the refreshed job. A line is addressed by its public id; a checklist item and a sample picture are fixed codes. */
export const getCrewField = (jobId: string, relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<CrewFieldData>>(field(jobId), { query: { relationshipId }, signal })

export const arriveCrewJob = (jobId: string, relationshipId?: string) =>
  http.post<Envelope<CrewFieldData>>(field(jobId, '/arrive'), undefined, { query: { relationshipId } })

export const setCrewCheck = (jobId: string, itemCode: string, done: boolean, relationshipId?: string) =>
  http.put<Envelope<CrewFieldData>>(field(jobId, `/checklist/${encodeURIComponent(itemCode)}`), { done }, { query: { relationshipId } })

export const addCrewLine = (jobId: string, line: { kind: string; itemCode: string | null; quantity: number }, relationshipId?: string) =>
  http.post<Envelope<CrewFieldData>>(field(jobId, '/lines'), line, { query: { relationshipId } })

export const removeCrewLine = (jobId: string, lineId: string, relationshipId?: string) =>
  http.delete<Envelope<CrewFieldData>>(field(jobId, `/lines/${encodeURIComponent(lineId)}`), { query: { relationshipId } })

export const addCrewEvidence = (jobId: string, sampleCode: string, relationshipId?: string) =>
  http.post<Envelope<CrewFieldData>>(field(jobId, '/evidence'), { sampleCode }, { query: { relationshipId } })

export const blockCrewJob = (jobId: string, reasonCode: string, relationshipId?: string) =>
  http.post<Envelope<CrewFieldData>>(field(jobId, '/exception'), { reasonCode }, { query: { relationshipId } })

export const completeCrewJob = (jobId: string, relationshipId?: string) =>
  http.post<Envelope<CrewFieldData>>(field(jobId, '/complete'), undefined, { query: { relationshipId } })

/** The property's side of Campus Crew (CRW4): the review queue in Facilities. A job is addressed by its public id; the decision answers with the refreshed queue. */
export const getCrewReviews = (signal?: AbortSignal) => http.get<Envelope<CrewReviewQueueData>>('/facilities/crew-reviews', { signal })

export const decideCrewReview = (jobId: string, decision: string, reasonCode: string | null) =>
  http.post<Envelope<CrewReviewQueueData>>(`/facilities/crew-reviews/${encodeURIComponent(jobId)}/decision`, { decision, reasonCode })

/** Campus Crew performance (CRW6): every company at the caller's properties, and the vendor person's own company. */
export const getCrewPerformance = (signal?: AbortSignal) => http.get<Envelope<CrewPerformanceData>>('/analytics/crew/performance', { signal })
export const getOwnCrewPerformance = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<CrewPerformanceData>>('/crew/performance', { query: { relationshipId }, signal })

/** Turn crews (CRW5). The signed-in vendor person's own batches; a batch and a turn are addressed by public id and every change answers with the refreshed list. */
export const getCrewBatches = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<CrewBatchesData>>('/crew/batches', { query: { relationshipId }, signal })

export const planCrewBatch = (v: { propertyId: string; phaseCode: string; workDate: string; leadId: string; turnIds: readonly string[] }, relationshipId?: string) =>
  http.post<Envelope<CrewBatchesData>>('/crew/batches', v, { query: { relationshipId } })

export const setCrewBatchUnit = (batchId: string, turnId: string, status: string, reasonCode: string | null, relationshipId?: string) =>
  http.put<Envelope<CrewBatchesData>>(`/crew/batches/${encodeURIComponent(batchId)}/units/${encodeURIComponent(turnId)}`, { status, reasonCode }, { query: { relationshipId } })

/** The property team's read of the batches at the properties they can see. */
export const getCrewBatchesForProperty = (signal?: AbortSignal) => http.get<Envelope<CrewBatchesPropertyData>>('/facilities/crew-batches', { signal })
