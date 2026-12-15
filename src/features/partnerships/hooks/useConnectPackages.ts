import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { approveConnectPackage, createConnectPackage, getStaffConnectPackages, rejectConnectPackage, submitConnectPackage } from '../../../shared/api/connectEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** Partner agreements in the staff user's scope with their reporting packages. The server decides what is in scope. */
export function useStaffConnectPackages() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'connect-packages', {}), queryFn: ({ signal }) => getStaffConnectPackages(signal), retry: false })
}

function useChange<A>(fn: (a: A) => Promise<unknown>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries() })
}
export const useCreateConnectPackage = () => useChange((b: { agreementId: string; title: string }) => createConnectPackage(b))
export const useSubmitConnectPackage = () => useChange((id: string) => submitConnectPackage(id))
export const useDecideConnectPackage = () => useChange((a: { id: string; approve: boolean; note: string }) => (a.approve ? approveConnectPackage : rejectConnectPackage)(a.id, a.note ? { note: a.note } : {}))
