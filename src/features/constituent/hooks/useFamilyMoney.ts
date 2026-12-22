import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getFamilyCharges, payFamilyCharge } from '../../../shared/api/familyMoneyEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

/** The signed-in family member's charges for one relationship (a public id). The key is owned by the signed-in person, so another sign-in never sees these. */
export function useFamilyCharges(relationshipId: string | undefined) {
  const userId = useSession()?.user.userId ?? ''
  return useQuery({
    queryKey: [...queryKeys.constituent({ userId, persona: null }, 'family'), 'charges', relationshipId ?? ''],
    queryFn: ({ signal }) => getFamilyCharges(relationshipId, signal),
  })
}

/** Paying changes a charge, so every family read of this person is refreshed afterwards. */
export function useFamilyPay(relationshipId: string | undefined) {
  const qc = useQueryClient()
  const userId = useSession()?.user.userId ?? ''
  return useMutation({
    mutationFn: (v: { chargeId: string; outcome: 'APPROVE' | 'DECLINE' }) => payFamilyCharge(v.chargeId, v.outcome, relationshipId),
    onSuccess: () => qc.invalidateQueries({ queryKey: queryKeys.constituent({ userId, persona: null }, 'family') }),
  })
}
