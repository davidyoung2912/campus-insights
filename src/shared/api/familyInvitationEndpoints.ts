import { http } from '../auth/instance'
import type {
  AcceptFamilyInvitationRequest, AcceptFamilyInvitationResult, CreateFamilyInvitationRequest, CreatedFamilyInvitation, Envelope, FamilyInvitationPreview, FamilyInvitationRow,
} from './types'

/** The invitee's two calls are anonymous: the token in the address is the only thing that opens one invitation, and it names no person. Nothing is stored in the browser. */
export const getFamilyInvitation = (token: string, signal?: AbortSignal) =>
  http.get<Envelope<FamilyInvitationPreview>>(`/family/invitations/${encodeURIComponent(token)}`, { anonymous: true, signal })

export const acceptFamilyInvitation = (token: string, body: AcceptFamilyInvitationRequest) =>
  http.post<Envelope<AcceptFamilyInvitationResult>>(`/family/invitations/${encodeURIComponent(token)}/accept`, body, { anonymous: true })

/** Staff support view and the offer and revoke actions (ADMIN.ACCESS). */
export const listFamilyInvitations = (signal?: AbortSignal) => http.get<Envelope<FamilyInvitationRow[]>>('/family/invitations', { signal })
export const createFamilyInvitation = (body: CreateFamilyInvitationRequest) => http.post<Envelope<CreatedFamilyInvitation>>('/family/invitations', body)
export const revokeFamilyInvitation = (invitationId: string) => http.post<void>(`/family/invitations/${invitationId}/revoke`)
