import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { decidePropertyTarget, getPropertyStructure, proposePropertyTarget, recordPropertyLifecycle } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { LifecycleChangeRequest, TargetProposalRequest } from '../../../shared/api/types'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

export function useStructure(propertyId: string, asOf: string) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'property-structure', { propertyId, asOf }), queryFn: ({ signal }) => getPropertyStructure(propertyId, asOf || undefined, signal) })
}

/** A structure change affects what several screens show, so the cache is refreshed after one. */
function useChange<A, R>(fn: (a: A) => Promise<R>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries() })
}

export const useRecordLifecycle = (propertyId: string) => useChange((b: LifecycleChangeRequest) => recordPropertyLifecycle(propertyId, b))
export const useProposeTarget = (propertyId: string) => useChange((b: TargetProposalRequest) => proposePropertyTarget(propertyId, b))
export const useDecideTarget = (propertyId: string) => useChange((a: { targetId: string; approve: boolean }) => decidePropertyTarget(propertyId, a.targetId, a.approve))
