import { http } from '../auth/instance'
import type { ConnectRelayShownData, Envelope, FamilyMoveInData, FamilyNotificationsData } from './types'

/** The signed-in family member's own move-in pages. There is no person identifier: "me" is whoever the token says. relationshipId is a public id. */
export const getFamilyMoveIn = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<FamilyMoveInData>>('/family/move-in', { query: { relationshipId }, signal })

/** Marks a checklist item done. The item is addressed by its code. */
export const completeFamilyChecklistItem = (itemCode: string, relationshipId?: string) =>
  http.post<Envelope<FamilyMoveInData>>(`/family/move-in/checklist/${encodeURIComponent(itemCode)}/done`, undefined, { query: { relationshipId } })

export const getFamilyNotifications = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<FamilyNotificationsData>>('/family/notifications', { query: { relationshipId }, signal })

export const setFamilyNotification = (category: string, enabled: boolean, relationshipId?: string) =>
  http.put<Envelope<FamilyNotificationsData>>(`/family/notifications/${encodeURIComponent(category)}`, { enabled }, { query: { relationshipId } })

/** The same links and relayed emergency notices for the property of the person's own family relationship. relationshipId is a public id. */
export const getFamilyConnect = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<ConnectRelayShownData>>('/family/connect', { query: { relationshipId }, signal })
