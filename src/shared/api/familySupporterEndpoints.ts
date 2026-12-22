import { http } from '../auth/instance'
import type {
  CreateFamilyCaseRequest, Envelope, FamilyAnswersData, FamilyArrivalData, FamilyCasesData, FamilyContactChangeRequest, FamilyContactData, FamilyProgressData, FamilySupportTasksData,
} from './types'

/** A family supporter's pages (FAMILY.USE, FAM7). "Me" is the token; the optional id is the person's own relationship. */
const base = '/family/supporter'
const read = <T>(path: string) => (relationshipId?: string, signal?: AbortSignal) => http.get<Envelope<T>>(`${base}/${path}`, { query: { relationshipId }, signal })

export const getSupporterProgress = read<FamilyProgressData>('progress')
export const getSupporterArrival = read<FamilyArrivalData>('arrival')
export const getSupporterTasks = read<FamilySupportTasksData>('tasks')
export const getSupporterContact = read<FamilyContactData>('contact')
export const getSupporterCases = read<FamilyCasesData>('cases')
export const getSupporterAnswers = read<FamilyAnswersData>('answers')

export const actOnSupporterTask = (taskId: string, action: 'acknowledge' | 'done', relationshipId?: string) =>
  http.post<Envelope<FamilySupportTasksData>>(`${base}/tasks/${taskId}/${action}`, undefined, { query: { relationshipId } })
export const setSupporterContact = (category: string, body: FamilyContactChangeRequest, relationshipId?: string) =>
  http.put<Envelope<FamilyContactData>>(`${base}/contact/${category}`, body, { query: { relationshipId } })
export const createSupporterCase = (body: CreateFamilyCaseRequest, relationshipId?: string) =>
  http.post<Envelope<FamilyCasesData>>(`${base}/cases`, body, { query: { relationshipId } })
