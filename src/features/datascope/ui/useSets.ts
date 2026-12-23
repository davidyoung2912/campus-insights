import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { deleteDataScopeSet, getDataScopeSets, saveDataScopeSet } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** The person's saved property sets, and saving and deleting them. */
export function useSets() {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const key = queryKeys.team(owner, 'datascope-sets')
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getDataScopeSets(signal) })
  const save = useMutation({ mutationFn: saveDataScopeSet, onSuccess: (data) => client.setQueryData(key, data) })
  const remove = useMutation({ mutationFn: deleteDataScopeSet, onSuccess: (data) => client.setQueryData(key, data) })
  return { sets: query.data?.data.sets ?? [], save, remove }
}
