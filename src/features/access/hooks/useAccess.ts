import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  approveReportRecipient, listPendingReportRecipients, cancelAccessDelegation, decideAccessDelegation, getAccessReview, listAccessDelegations, listAccessDomains, listAccessPeople, recordAccessReview, requestAccessDelegation, revokeAccessDelegation,
} from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DelegationCreateRequest } from '../../../shared/api/types'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

function useRead<T>(name: string, fn: (signal: AbortSignal) => Promise<T>, enabled = true) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, `access-${name}`, {}), queryFn: ({ signal }) => fn(signal), enabled })
}

export const useDelegations = () => useRead('delegations', listAccessDelegations)
export const usePeople = (enabled: boolean) => useRead('people', listAccessPeople, enabled)
export const useAccessReview = (enabled: boolean) => useRead('review', getAccessReview, enabled)
export const useAccessDomains = (enabled: boolean) => useRead('domains', listAccessDomains, enabled)

/** An access change alters what a person can see, so the whole cache is refreshed after one. */
function useChange<A, R>(fn: (a: A) => Promise<R>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries() })
}

export const usePendingRecipients = (enabled: boolean) => useRead('recipients', listPendingReportRecipients, enabled)
export const useApproveRecipient = () => useChange((id: string) => approveReportRecipient(id))
export const useRequestDelegation = () => useChange((b: DelegationCreateRequest) => requestAccessDelegation(b))
export const useDecideDelegation = () => useChange((a: { id: string; approve: boolean; note?: string }) => decideAccessDelegation(a.id, a.approve, a.note))
export const useCancelDelegation = () => useChange((id: string) => cancelAccessDelegation(id))
export const useRevokeDelegation = () => useChange((id: string) => revokeAccessDelegation(id))
export const useRecordReview = () => useChange((a: { grantId: string; decision: 'CERTIFIED' | 'REVOKED'; note?: string }) => recordAccessReview(a))
