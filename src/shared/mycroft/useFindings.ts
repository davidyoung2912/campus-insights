import { useQuery } from '@tanstack/react-query'
import { listMyFindings } from '../api/endpoints'
import { queryKeys } from '../api/queryKeys'
import { useWorkspace } from '../workspace/useWorkspace'
import { canReadFindings } from './liveModel'

/** The open findings addressed to this person, newest-severity first. Read again when a live hint says one changed; only asked for by someone who may read findings. */
export function useMyOpenFindings() {
  const { owner, user } = useWorkspace()
  return useQuery({
    queryKey: queryKeys.mycroft(owner, 'findings', 'open'),
    queryFn: ({ signal }) => listMyFindings({ scope: 'open', limit: 50 }, signal),
    enabled: canReadFindings(user?.permissions),
    staleTime: 30_000,
  })
}
