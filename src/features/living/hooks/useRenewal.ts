import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { decideRenewal, getRenewalGroup, getRenewalOffer } from '../../../shared/api/livingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useLiving } from './livingContext'

/** The renewal phase's reads and its one write (Campus Living CL11). The write replaces the cached offer with the server's answer and re-reads what it changes: the group and the inbox. */

export function useRenewalOffer() {
  const { owner } = useLiving()
  return useQuery({ queryKey: queryKeys.livingMoveIn(owner, 'renewal', 'offer'), queryFn: ({ signal }) => getRenewalOffer(signal), select: (a) => a.data })
}

export function useRenewalGroup() {
  const { owner } = useLiving()
  return useQuery({ queryKey: queryKeys.livingMoveIn(owner, 'renewal', 'group'), queryFn: ({ signal }) => getRenewalGroup(signal), select: (a) => a.data })
}

export function useDecideRenewal() {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: decideRenewal,
    onSuccess: (answer) => {
      queryClient.setQueryData(queryKeys.livingMoveIn(owner, 'renewal', 'offer'), answer)
      void queryClient.invalidateQueries()
    },
    onError: () => void queryClient.invalidateQueries({ queryKey: queryKeys.livingMoveIn(owner, 'renewal') }),
  })
}
