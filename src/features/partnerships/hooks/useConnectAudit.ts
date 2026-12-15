import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getConnectAudit, recordConnectAgreementReview, replyConnectComment } from '../../../shared/api/connectEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** Review standing, publications, waiting comments and the access trail in the staff user's scope. The server decides what is in scope. */
export function useConnectAudit() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'connect-audit', {}), queryFn: ({ signal }) => getConnectAudit(signal), retry: false })
}

function useChange<A>(fn: (a: A) => Promise<unknown>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries() })
}
export const useReplyConnectComment = () => useChange((a: { id: string; note: string }) => replyConnectComment(a.id, { note: a.note }))
export const useRecordConnectReview = () => useChange((agreementId: string) => recordConnectAgreementReview(agreementId))
