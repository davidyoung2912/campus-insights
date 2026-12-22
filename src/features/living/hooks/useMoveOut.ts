import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { advanceMoveOutDemo, answerMoveOutPulse, bookMoveOut, getMoveOut, setForwardingAddress, setMoveOutCheck } from '../../../shared/api/livingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { ForwardingRequest, MoveOutBookRequest, MoveOutPulseRequest } from '../../../shared/api/types'
import { useLiving } from './livingContext'

/** The move-out phase's one read and its writes (Campus Living CL12). Every write answers with the whole page data. */

export type MoveOutWrite =
  | { type: 'check'; code: string; done: boolean }
  | { type: 'book'; kind: string; body: MoveOutBookRequest }
  | { type: 'forwarding'; body: ForwardingRequest }
  | { type: 'pulse'; body: MoveOutPulseRequest }
  | { type: 'demo' }

const send = (w: MoveOutWrite) =>
  w.type === 'check' ? setMoveOutCheck(w.code, { done: w.done })
    : w.type === 'book' ? bookMoveOut(w.kind, w.body)
      : w.type === 'forwarding' ? setForwardingAddress(w.body)
        : w.type === 'pulse' ? answerMoveOutPulse(w.body)
          : advanceMoveOutDemo()

export function useMoveOut() {
  const { owner } = useLiving()
  // A deduction is answered on its update page, so the page reads again each time it is opened.
  return useQuery({ queryKey: queryKeys.livingMoveIn(owner, 'move-out'), queryFn: ({ signal }) => getMoveOut(signal), select: (a) => a.data, refetchOnMount: 'always' })
}

export function useMoveOutWrite() {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: send,
    onSuccess: (answer) => {
      queryClient.setQueryData(queryKeys.livingMoveIn(owner, 'move-out'), answer)
      void queryClient.invalidateQueries()
    },
    onError: () => void queryClient.invalidateQueries({ queryKey: queryKeys.livingMoveIn(owner, 'move-out') }),
  })
}
