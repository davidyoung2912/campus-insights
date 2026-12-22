import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import * as api from '../../../shared/api/leasingManagerEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

/** The keys are owned by the signed-in person, so another person never reads them from the cache. */
function useKey() {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'leasing'), 'manage'] as const
}

export function useManagerMeasures(propertyId: string, extraPlaces: number) {
  return useQuery({ queryKey: [...useKey(), 'measures', propertyId, extraPlaces], queryFn: ({ signal }) => api.getManagerMeasures(propertyId, extraPlaces, signal), retry: false, staleTime: 0 })
}

export function useManagerRecovery() {
  return useQuery({ queryKey: [...useKey(), 'recovery'], queryFn: ({ signal }) => api.getManagerRecovery(signal), retry: false, staleTime: 0 })
}

export function useLateOpenings() {
  return useQuery({ queryKey: [...useKey(), 'late-openings'], queryFn: ({ signal }) => api.getLateOpenings(signal), retry: false, staleTime: 0 })
}

/** A change moves records between lists, so the reads are asked for again, whether the write worked or met a conflict. */
function useWrite<V>(fn: (v: V) => Promise<unknown>) {
  const qc = useQueryClient()
  const key = useKey()
  return useMutation({ mutationFn: fn, onSettled: () => qc.invalidateQueries({ queryKey: key }) })
}

export const useReviewFinding = () => useWrite((v: { id: string; body: Parameters<typeof api.reviewFinding>[1] }) => api.reviewFinding(v.id, v.body))
export const useAddPlan = () => useWrite(api.addRecoveryPlan)
export const useMilestone = () => useWrite((v: { planId: string; id: string; done: boolean }) => api.setMilestone(v.planId, v.id, v.done))
export const usePlanCheck = () => useWrite((v: { planId: string; note: string | null }) => api.addPlanCheck(v.planId, v.note))
export const useClosePlan = () => useWrite((v: { planId: string; status: 'COMPLETED' | 'CANCELLED' }) => api.closePlan(v.planId, v.status))
export const useDraftBrief = () => useWrite(() => api.draftBrief())
export const useApproveBrief = () => useWrite(api.approveBrief)
