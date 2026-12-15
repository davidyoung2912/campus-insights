import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { acceptConnectEvidence, completeConnectRecord, createConnectRecord, getStaffConnectObligations, returnConnectEvidence } from '../../../shared/api/connectEndpoints'
import type { CreateConnectRecordRequest } from '../../../shared/api/types'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** Partner registers in the staff user's scope. The server decides what is in scope. */
export function useStaffConnectObligations() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'connect-obligations', {}), queryFn: ({ signal }) => getStaffConnectObligations(signal), retry: false })
}

function useChange<A>(fn: (a: A) => Promise<unknown>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries() })
}
export const useAcceptConnectEvidence = () => useChange((id: string) => acceptConnectEvidence(id))
export const useReturnConnectEvidence = () => useChange((a: { id: string; reason: string }) => returnConnectEvidence(a.id, { reason: a.reason as 'INCOMPLETE' }))
export const useCreateConnectRecord = () => useChange((b: CreateConnectRecordRequest) => createConnectRecord(b))
export const useCompleteConnectRecord = () => useChange((id: string) => completeConnectRecord(id))
