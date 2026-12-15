import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getFamilyTasks, signFamilyDocument, submitFamilyInsuranceProof } from '../../../shared/api/familyWorkEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { SubmitInsuranceProofRequest } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'

/** The signed-in family member's tasks and documents for one relationship (a public id). The key is owned by the signed-in person, so another sign-in never sees these. */
export function useFamilyTasks(relationshipId: string | undefined) {
  const userId = useSession()?.user.userId ?? ''
  return useQuery({
    queryKey: [...queryKeys.constituent({ userId, persona: null }, 'family'), 'tasks', relationshipId ?? ''],
    queryFn: ({ signal }) => getFamilyTasks(relationshipId, signal),
  })
}

/** Both actions change a task, so every family read of this person is refreshed afterwards (the key prefix includes the person). */
export function useFamilyActions(relationshipId: string | undefined) {
  const qc = useQueryClient()
  const userId = useSession()?.user.userId ?? ''
  const refresh = () => qc.invalidateQueries({ queryKey: queryKeys.constituent({ userId, persona: null }, 'family') })
  const sign = useMutation({ mutationFn: (documentId: string) => signFamilyDocument(documentId, relationshipId), onSuccess: refresh })
  const proof = useMutation({ mutationFn: (v: { documentId: string; body: SubmitInsuranceProofRequest }) => submitFamilyInsuranceProof(v.documentId, v.body, relationshipId), onSuccess: refresh })
  return { sign, proof }
}
