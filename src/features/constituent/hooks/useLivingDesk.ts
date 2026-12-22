import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getDeskWorkspace } from '../../../shared/api/livingDeskEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DeskWorkspace, Envelope } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'

/** The key is owned by the signed-in person, so another person never reads it from the cache. */
function useOwnKey() {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'living'), 'desk'] as const
}

export function useDeskWorkspace() {
  return useQuery({ queryKey: useOwnKey(), queryFn: ({ signal }) => getDeskWorkspace(signal), retry: false, staleTime: 0 })
}

/** Every write answers with the refreshed workspace, which replaces the cached one. */
export function useDeskWrite<V>(fn: (v: V) => Promise<Envelope<DeskWorkspace>>) {
  const qc = useQueryClient()
  const key = useOwnKey()
  return useMutation({ mutationFn: fn, onSuccess: (r) => qc.setQueryData(key, r) })
}
