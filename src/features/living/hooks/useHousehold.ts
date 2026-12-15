import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { confirmAgreement, demoConfirmAgreement, getAgreement, getChores, getHousehold, markChoreDone, proposeAgreement, saveSharing } from '../../../shared/api/livingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useLiving } from './livingContext'

/** The household's reads and writes for the signed-in resident (Campus Living CL10). A write replaces the cached answer with the one the server sent back. */

const key = (owner: ReturnType<typeof useLiving>['owner'], part: string) => queryKeys.livingMoveIn(owner, 'household', part)

function useListMutation<V, T>(part: string, fn: (v: V) => Promise<T>) {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onSuccess: (answer) => queryClient.setQueryData(key(owner, part), answer),
    onError: () => void queryClient.invalidateQueries({ queryKey: key(owner, part) }),
  })
}

export function useHousehold() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'intro'), queryFn: ({ signal }) => getHousehold(signal), select: (a) => a.data })
}
export const useSaveSharing = () => useListMutation('intro', saveSharing)

export function useAgreement() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'agreement'), queryFn: ({ signal }) => getAgreement(signal), select: (a) => a.data })
}
export const useProposeAgreement = () => useListMutation('agreement', proposeAgreement)
export const useConfirmAgreement = () => useListMutation('agreement', () => confirmAgreement())
export const useDemoConfirmAgreement = () => useListMutation('agreement', () => demoConfirmAgreement())

export function useChores() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'chores'), queryFn: ({ signal }) => getChores(signal), select: (a) => a.data })
}
export const useMarkChoreDone = () => useListMutation('chores', markChoreDone)
