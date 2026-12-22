import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getAssistantWorkspace } from '../../../shared/api/livingAssistantEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { AssistantWorkspace, Envelope } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'

/** The key is owned by the signed-in person, so another person never reads it from the cache. */
function useOwnKey() {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'living'), 'assistant'] as const
}

export function useAssistantWorkspace() {
  return useQuery({ queryKey: useOwnKey(), queryFn: ({ signal }) => getAssistantWorkspace(signal), retry: false, staleTime: 0 })
}

/** Every write answers with the refreshed workspace, which replaces the cached one. */
export function useAssistantWrite<V>(fn: (v: V) => Promise<Envelope<AssistantWorkspace>>) {
  const qc = useQueryClient()
  const key = useOwnKey()
  return useMutation({ mutationFn: fn, onSuccess: (r) => qc.setQueryData(key, r) })
}
