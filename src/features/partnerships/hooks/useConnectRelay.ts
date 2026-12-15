import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { approveConnectLink, clearConnectNotice, createConnectLink, getStaffConnectRelay, relayConnectNotice, withdrawConnectLink } from '../../../shared/api/connectEndpoints'
import type { CreateConnectLinkRequest, RelayConnectNoticeRequest } from '../../../shared/api/types'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** Connect links and relayed notices in the staff user's scope. The server decides what is in scope. */
export function useStaffConnectRelay() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'connect-relay', {}), queryFn: ({ signal }) => getStaffConnectRelay(signal), retry: false })
}

function useChange<A>(fn: (a: A) => Promise<unknown>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries() })
}
export const useCreateConnectLink = () => useChange((b: CreateConnectLinkRequest) => createConnectLink(b))
export const useApproveConnectLink = () => useChange((id: string) => approveConnectLink(id))
export const useWithdrawConnectLink = () => useChange((id: string) => withdrawConnectLink(id))
export const useRelayConnectNotice = () => useChange((b: RelayConnectNoticeRequest) => relayConnectNotice(b))
export const useClearConnectNotice = () => useChange((id: string) => clearConnectNotice(id))
