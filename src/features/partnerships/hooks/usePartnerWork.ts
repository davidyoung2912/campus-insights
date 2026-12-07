import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { approvePartnerPack, createPartnerIssue, generatePartnerPack, listPartnerCommitments, listPartnerIssues, listPartnerPacks, listPartnerships, resolvePartnerIssue } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

export function useAgreements() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'partnership-list', {}), queryFn: ({ signal }) => listPartnerships(signal) })
}
export function usePacks(id: string) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'partner-packs', { id }), queryFn: ({ signal }) => listPartnerPacks(id, signal), enabled: !!id })
}
export function useIssues(id: string) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'partner-issues', { id }), queryFn: ({ signal }) => listPartnerIssues(id, signal), enabled: !!id })
}
export function useCommitments(id: string) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'partner-commitments', { id }), queryFn: ({ signal }) => listPartnerCommitments(id, signal), enabled: !!id })
}
function useChange<A, R>(fn: (a: A) => Promise<R>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries() })
}
export const useGeneratePack = (id: string) => useChange(() => generatePartnerPack(id))
export const useApprovePack = (id: string) => useChange((packId: string) => approvePartnerPack(id, packId))
export const useCreateIssue = (id: string) => useChange((b: { title: string; severityCode: string; dueDate?: string }) => createPartnerIssue(id, b))
export const useResolveIssue = (id: string) => useChange((a: { issueId: string; note: string }) => resolvePartnerIssue(id, a.issueId, a.note))
