import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getHouseholdWorkspace } from '../../../shared/api/livingHouseholdEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { Envelope, HouseholdWorkspace } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'

/** The key is owned by the signed-in person, so another person never reads it from the cache. */
function useOwnKey() {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'living'), 'household'] as const
}

export function useHouseholdWorkspace() {
  return useQuery({ queryKey: useOwnKey(), queryFn: ({ signal }) => getHouseholdWorkspace(signal), retry: false, staleTime: 0 })
}

/** Every write answers with the refreshed workspace, which replaces the cached one. */
export function useHouseholdWrite<V>(fn: (v: V) => Promise<Envelope<HouseholdWorkspace>>) {
  const qc = useQueryClient()
  const key = useOwnKey()
  return useMutation({ mutationFn: fn, onSuccess: (r) => qc.setQueryData(key, r) })
}
