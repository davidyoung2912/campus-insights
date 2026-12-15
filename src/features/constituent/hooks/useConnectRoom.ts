import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { addConnectComment, getConnectEvidenceRoom } from '../../../shared/api/connectEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

/** The evidence room under one agreement (CON6). Asking for it is recorded on the server by role and time. */
export function useConnectRoom(agreementId: string, relationshipId: string | undefined, enabled: boolean) {
  const userId = useSession()?.user.userId ?? ''
  return useQuery({
    queryKey: [...queryKeys.constituent({ userId, persona: null }, 'connect'), 'room', agreementId, relationshipId ?? ''],
    queryFn: ({ signal }) => getConnectEvidenceRoom(agreementId, relationshipId, signal),
    enabled,
  })
}

/** Add a comment to one approved package; the refreshed room comes back. */
export function useAddConnectComment(agreementId: string, relationshipId: string | undefined) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (a: { packageId: string; note: string }) => addConnectComment(agreementId, a.packageId, { note: a.note }, relationshipId),
    onSuccess: () => qc.invalidateQueries(),
  })
}
