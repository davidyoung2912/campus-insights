import { http } from '../auth/instance'
import type { AssignFamilyTaskRequest, CreatedFamilyInvitation, CreateFamilyShareRequest, Envelope, FamilyScopeData, FamilySharingData, UpdateFamilyShareRequest } from './types'

/** The resident's own "Family access" (LIVING.USE). No person identifier: "me" is the token; the ids are public ids of an access or an invitation. */
export const getLivingFamily = (signal?: AbortSignal) => http.get<Envelope<FamilySharingData>>('/living/family', { signal })
export const createLivingFamilyInvitation = (body: CreateFamilyShareRequest) => http.post<Envelope<CreatedFamilyInvitation>>('/living/family/invitations', body)
export const withdrawLivingFamilyInvitation = (invitationId: string) => http.post<Envelope<FamilySharingData>>(`/living/family/invitations/${invitationId}/withdraw`)
export const updateLivingFamilyShare = (relationshipId: string, body: UpdateFamilyShareRequest) => http.put<Envelope<FamilySharingData>>(`/living/family/${relationshipId}`, body)
export const revokeLivingFamilyShare = (relationshipId: string) => http.post<Envelope<FamilySharingData>>(`/living/family/${relationshipId}/revoke`)

export const assignLivingFamilyTask = (relationshipId: string, body: AssignFamilyTaskRequest) => http.post<Envelope<FamilySharingData>>(`/living/family/${relationshipId}/tasks`, body)
export const withdrawLivingFamilyTask = (taskId: string) => http.post<Envelope<FamilySharingData>>(`/living/family/tasks/${taskId}/withdraw`)

/** A supporter's or delegate's own access (FAMILY.USE). */
export const getFamilySharing = (relationshipId?: string, signal?: AbortSignal) => http.get<Envelope<FamilyScopeData>>('/family/sharing', { query: { relationshipId }, signal })
export const leaveFamilySharing = (relationshipId?: string) => http.post<void>('/family/sharing/leave', undefined, { query: { relationshipId } })
