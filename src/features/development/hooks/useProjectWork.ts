import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { addProjectGateEvidence, decideProjectGate, getDevelopmentComparison, listProjectGates, requestProjectGate } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

export function useComparison() {
  const { owner, selection } = useWorkspace()
  const filters = selection ? dashboardQuery(selection) : null
  return useQuery({ queryKey: queryKeys.analytics(owner, 'development-comparison', filters ?? {}), queryFn: ({ signal }) => getDevelopmentComparison(filters ?? {}, signal), enabled: filters !== null })
}
export function useGates(projectId: string) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'project-gates', { projectId }), queryFn: ({ signal }) => listProjectGates(projectId, signal), enabled: !!projectId })
}
function useChange<A, R>(fn: (a: A) => Promise<R>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries() })
}
export const useRequestGate = (projectId: string) => useChange((code: string) => requestProjectGate(projectId, code))
export const useAddEvidence = (projectId: string) => useChange((a: { gateId: string; title: string; referenceCode: string }) => addProjectGateEvidence(projectId, a.gateId, { title: a.title, referenceCode: a.referenceCode }))
export const useDecideGate = (projectId: string) => useChange((a: { gateId: string; approve: boolean; note?: string }) => decideProjectGate(projectId, a.gateId, a.approve, a.note))
