import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { completeFamilyChecklistItem, getFamilyConnect, getFamilyMoveIn, getFamilyNotifications, setFamilyNotification } from '../../../shared/api/familyMoveInEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

function useOwnKey() {
  const userId = useSession()?.user.userId ?? ''
  return queryKeys.constituent({ userId, persona: null }, 'family')
}

/** The signed-in family member's move-in pages for one relationship (a public id). The key is owned by the signed-in person. */
export function useFamilyMoveIn(relationshipId: string | undefined) {
  const base = useOwnKey()
  return useQuery({ queryKey: [...base, 'move-in', relationshipId ?? ''], queryFn: ({ signal }) => getFamilyMoveIn(relationshipId, signal) })
}

/** Ticking an item changes the checklist and what would be sent, so every family read of this person is refreshed afterwards. */
export function useFamilyChecklistDone(relationshipId: string | undefined) {
  const qc = useQueryClient()
  const base = useOwnKey()
  return useMutation({
    mutationFn: (itemCode: string) => completeFamilyChecklistItem(itemCode, relationshipId),
    onSuccess: () => qc.invalidateQueries({ queryKey: base }),
  })
}

export function useFamilyNotifications(relationshipId: string | undefined) {
  const base = useOwnKey()
  return useQuery({ queryKey: [...base, 'notifications', relationshipId ?? ''], queryFn: ({ signal }) => getFamilyNotifications(relationshipId, signal) })
}

export function useFamilyNotificationChoice(relationshipId: string | undefined) {
  const qc = useQueryClient()
  const base = useOwnKey()
  return useMutation({
    mutationFn: (v: { category: string; enabled: boolean }) => setFamilyNotification(v.category, v.enabled, relationshipId),
    onSuccess: () => qc.invalidateQueries({ queryKey: base }),
  })
}

/** The links and relayed emergency notices Campus Connect shares for the property of one relationship (a public id). */
export function useFamilyConnect(relationshipId: string | undefined) {
  const base = useOwnKey()
  return useQuery({ queryKey: [...base, 'connect', relationshipId ?? ''], queryFn: ({ signal }) => getFamilyConnect(relationshipId, signal), select: (a) => a.data, retry: false })
}
