import { http } from '../auth/instance'
import type { Envelope, FamilySignResult, FamilyTasksData, SubmitInsuranceProofRequest } from './types'

/** The signed-in family member's own tasks and documents. There is no person identifier: "me" is whoever the token says. relationshipId is a public id. */
export const getFamilyTasks = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<FamilyTasksData>>('/family/tasks', { query: { relationshipId }, signal })

/** The simulated signing page, confirmed. Nothing is sent to a signing provider. */
export const signFamilyDocument = (documentId: string, relationshipId?: string) =>
  http.post<Envelope<FamilySignResult>>(`/family/documents/${documentId}/sign`, undefined, { query: { relationshipId } })

export const submitFamilyInsuranceProof = (documentId: string, body: SubmitInsuranceProofRequest, relationshipId?: string) =>
  http.post<Envelope<FamilyTasksData>>(`/family/documents/${documentId}/proof`, body, { query: { relationshipId } })
