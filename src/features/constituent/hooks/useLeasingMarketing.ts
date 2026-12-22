import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import * as api from '../../../shared/api/leasingMarketingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

/** The keys are owned by the signed-in person, so another person never reads them from the cache. */
function useKey() {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'leasing'), 'marketing'] as const
}

export function useMarketing() {
  return useQuery({ queryKey: useKey(), queryFn: ({ signal }) => api.getMarketing(signal), retry: false, staleTime: 0 })
}

/** A change moves records between lists, so the workspace is asked for again, whether the write worked or met a conflict. */
export function useMarketingWrite() {
  const qc = useQueryClient()
  const key = useKey()
  return useMutation({ mutationFn: (run: () => Promise<unknown>) => run(), onSettled: () => qc.invalidateQueries({ queryKey: key }) })
}
