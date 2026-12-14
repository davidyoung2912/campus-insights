import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { acknowledgeMycroftFinding, assignMycroftFinding, commentOnMycroftFinding, getMycroftFinding } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { isApiError } from '../../../shared/api/errors'
import { useLiveStatus } from '../../../shared/mycroft/liveState'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** One finding. A live hint reads it again at once; without the hub it is read every 15 seconds. A 404 is final (not theirs, out of scope, or no longer allowed): it is not retried. */
export function useFinding(id: string) {
  const { owner } = useWorkspace()
  const live = useLiveStatus() === 'live'
  return useQuery({
    queryKey: queryKeys.mycroft(owner, 'finding', id),
    queryFn: ({ signal }) => getMycroftFinding(id, signal),
    refetchInterval: live ? false : 15_000,
    retry: (count, error) => !(isApiError(error) && (error.code === 'notFound' || error.code === 'forbidden')) && count < 2,
  })
}

/** Acknowledge, comment and hand on: each saves, then the finding, the list and the bell are read again. */
export function useFindingActions(id: string) {
  const client = useQueryClient()
  const { owner } = useWorkspace()
  const done = () => {
    void client.invalidateQueries({ queryKey: queryKeys.mycroft(owner) })
    void client.invalidateQueries({ queryKey: queryKeys.work(owner, 'notifications') })
    void client.invalidateQueries({ queryKey: queryKeys.work(owner, 'winston-briefing') })
  }
  return {
    acknowledge: useMutation({ mutationFn: () => acknowledgeMycroftFinding(id), onSuccess: done }),
    comment: useMutation({ mutationFn: (text: string) => commentOnMycroftFinding(id, text.trim()), onSuccess: done }),
    assign: useMutation({ mutationFn: (body: { assigneeId: string; note?: string }) => assignMycroftFinding(id, body), onSuccess: done }),
  }
}
