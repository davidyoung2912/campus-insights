import { http } from '../auth/instance'
import type {
  ConfirmFamilyVerificationRequest, DeskDelegatePickupsData, Envelope, FamilyContactChangeRequest, FamilyContactNoticeData, FamilyDelayViewData, FamilyDelegateArrivalData,
  FamilyPickupsData, FamilyReceiptData, FamilyResidentDelegateData, FamilyStatusData, FamilySupportTasksData, FamilyVerificationData, ReportFamilyDelayRequest, StartFamilyVerificationRequest,
} from './types'

/** The move-in delegate's pages and the Contacts pages (FAMILY.USE, FAM8), with the resident's and front desk's side of a pickup. "Me" is the token. */
const read = <T>(path: string) => (relationshipId?: string, signal?: AbortSignal) => http.get<Envelope<T>>(path, { query: { relationshipId }, signal })
const post = <T>(path: string, body: unknown, relationshipId?: string) => http.post<Envelope<T>>(path, body, { query: { relationshipId } })
const delegate = '/family/delegate'
const contacts = '/family/contacts'
const id = encodeURIComponent

export const getDelegateArrival = read<FamilyDelegateArrivalData>(`${delegate}/arrival`)
export const getDelegateTasks = read<FamilySupportTasksData>(`${delegate}/tasks`)
export const getDelegatePickups = read<FamilyPickupsData>(`${delegate}/pickups`)
export const getDelegateStatus = read<FamilyStatusData>(`${delegate}/status`)
export const getDelegateDelay = read<FamilyDelayViewData>(`${delegate}/delay`)
export const getDelegateReceipt = read<FamilyReceiptData>(`${delegate}/receipt`)
export const getContactVerification = read<FamilyVerificationData>(`${contacts}/verification`)
export const getContactNotices = read<FamilyContactNoticeData>(`${contacts}/notices`)

export const completeDelegateTask = (taskId: string, relationshipId?: string) => post<FamilySupportTasksData>(`${delegate}/tasks/${id(taskId)}/done`, undefined, relationshipId)
export const reportDelegateDelay = (body: ReportFamilyDelayRequest, relationshipId?: string) => post<FamilyDelayViewData>(`${delegate}/delay`, body, relationshipId)
export const withdrawDelegateDelay = (relationshipId?: string) => post<FamilyDelayViewData>(`${delegate}/delay/withdraw`, undefined, relationshipId)
export const startContactVerification = (body: StartFamilyVerificationRequest, relationshipId?: string) => post<FamilyVerificationData>(`${contacts}/verification/start`, body, relationshipId)
export const confirmContactVerification = (body: ConfirmFamilyVerificationRequest, relationshipId?: string) => post<FamilyVerificationData>(`${contacts}/verification/confirm`, body, relationshipId)
export const setContactNotice = (category: string, body: FamilyContactChangeRequest, relationshipId?: string) =>
  http.put<Envelope<FamilyContactNoticeData>>(`${contacts}/notices/${id(category)}`, body, { query: { relationshipId } })

export const getResidentDelegates = (signal?: AbortSignal) => http.get<Envelope<FamilyResidentDelegateData>>('/living/family/delegates', { signal })
export const nameResidentPickup = (relationshipId: string, itemCode: string) => http.post<Envelope<FamilyResidentDelegateData>>(`/living/family/${id(relationshipId)}/pickups`, { itemCode })
export const withdrawResidentPickup = (pickupId: string) => http.post<Envelope<FamilyResidentDelegateData>>(`/living/family/pickups/${id(pickupId)}/withdraw`, undefined)

export const getDeskDelegatePickups = (signal?: AbortSignal) => http.get<Envelope<DeskDelegatePickupsData>>('/living/team/desk/delegate-pickups', { signal })
export const releaseDeskDelegatePickup = (code: string) => http.post<Envelope<DeskDelegatePickupsData>>('/living/team/desk/delegate-pickups/release', { code })
