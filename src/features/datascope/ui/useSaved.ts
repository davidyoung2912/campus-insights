import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { deleteDataScopeAnalysis, listDataScopeAnalyses, saveDataScopeAnalysis, updateDataScopeAnalysis } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DataScopeSaveRequest } from '../../../shared/api/types'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** The person's saved analyses and the published starters, with the changes they may make. */
export function useSaved() {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const key = queryKeys.team(owner, 'datascope-saved')
  const list = useQuery({ queryKey: key, queryFn: ({ signal }) => listDataScopeAnalyses(signal) })
  const done = () => Promise.all([client.invalidateQueries({ queryKey: key }), client.invalidateQueries({ queryKey: queryKeys.team(owner, 'datascope-opened') })])
  const save = useMutation({ mutationFn: (request: DataScopeSaveRequest) => saveDataScopeAnalysis(request), onSuccess: done })
  const change = useMutation({ mutationFn: ({ id, request }: { id: string; request: DataScopeSaveRequest }) => updateDataScopeAnalysis(id, request), onSuccess: done })
  const remove = useMutation({ mutationFn: (id: string) => deleteDataScopeAnalysis(id), onSuccess: done })
  return { analyses: list.data?.data.analyses ?? [], canPublish: list.data?.data.canPublish ?? false, list, save, change, remove }
}
