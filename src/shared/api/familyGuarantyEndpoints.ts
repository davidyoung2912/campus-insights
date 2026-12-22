import { http } from '../auth/instance'
import type { CreateFamilyCaseRequest, Envelope, FamilyCasesData, FamilyGuarantyData, FamilyGuarantyHistoryData } from './types'

/** The signed-in guarantor's own guaranty. No route names a person; relationshipId is a public id. */
export const getFamilyGuaranty = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<FamilyGuarantyData>>('/family/guaranty', { query: { relationshipId }, signal })

export const getFamilyGuarantyHistory = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<FamilyGuarantyHistoryData>>('/family/guaranty/history', { query: { relationshipId }, signal })

export const getFamilyGuarantyCases = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<FamilyCasesData>>('/family/guaranty/cases', { query: { relationshipId }, signal })

export const askFamilyGuarantyCase = (body: CreateFamilyCaseRequest, relationshipId?: string) =>
  http.post<Envelope<FamilyCasesData>>('/family/guaranty/cases', body, { query: { relationshipId } })
