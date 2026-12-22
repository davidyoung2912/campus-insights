import { http } from '../auth/instance'
import type {
  CreateFamilyPayerCaseRequest, Envelope, FamilyAutopayViewData, FamilyBillingAnswersData, FamilyContactChangeRequest, FamilyPayerAuthorityData, FamilyPayerCasesData, FamilyPaymentsData,
  FamilyRemindersData, SetFamilyAutopayRequest,
} from './types'

/** The signed-in authorized payer's own record, payments and choices. No route names a person; relationshipId is a public id. */
const get = <T>(path: string, relationshipId?: string, signal?: AbortSignal) => http.get<Envelope<T>>(path, { query: { relationshipId }, signal })

export const getFamilyPayerAuthority = (relationshipId?: string, signal?: AbortSignal) => get<FamilyPayerAuthorityData>('/family/payer/authority', relationshipId, signal)
export const getFamilyPayments = (relationshipId?: string, signal?: AbortSignal) => get<FamilyPaymentsData>('/family/payer/payments', relationshipId, signal)
export const exportFamilyPayments = (relationshipId?: string) => http.getBlob('/family/payer/payments/export', { query: { relationshipId } })
export const getFamilyAutopay = (relationshipId?: string, signal?: AbortSignal) => get<FamilyAutopayViewData>('/family/payer/autopay', relationshipId, signal)
export const setFamilyAutopay = (body: SetFamilyAutopayRequest, relationshipId?: string) =>
  http.put<Envelope<FamilyAutopayViewData>>('/family/payer/autopay', body, { query: { relationshipId } })
export const endFamilyAutopay = (relationshipId?: string) =>
  http.post<Envelope<FamilyAutopayViewData>>('/family/payer/autopay/end', undefined, { query: { relationshipId } })
export const getFamilyPayerReminders = (relationshipId?: string, signal?: AbortSignal) => get<FamilyRemindersData>('/family/payer/reminders', relationshipId, signal)
export const setFamilyPayerReminder = (category: string, body: FamilyContactChangeRequest, relationshipId?: string) =>
  http.put<Envelope<FamilyRemindersData>>(`/family/payer/reminders/${category}`, body, { query: { relationshipId } })
export const getFamilyPayerCases = (relationshipId?: string, signal?: AbortSignal) => get<FamilyPayerCasesData>('/family/payer/cases', relationshipId, signal)
export const askFamilyPayerCase = (body: CreateFamilyPayerCaseRequest, relationshipId?: string) =>
  http.post<Envelope<FamilyPayerCasesData>>('/family/payer/cases', body, { query: { relationshipId } })
export const getFamilyBillingAnswers = (relationshipId?: string, signal?: AbortSignal) => get<FamilyBillingAnswersData>('/family/payer/answers', relationshipId, signal)
