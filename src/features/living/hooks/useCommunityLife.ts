import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  addBill, addPost, cancelRsvp, setEventInterests, claimPackingItem, deleteBill, demoApprovePost, getAnnouncements, getBills, getBoard, getClubs, getEvents, getPacking, joinClub, leaveClub, releasePackingItem,
  reportPost, resolvePost, rsvpEvent,
} from '../../../shared/api/livingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useLiving } from './livingContext'

/**
 * Community life's reads and writes for the signed-in resident (Campus Living CL10b). Every key starts with the resident. A write replaces the cached answer with the one the server sent
 * back; a refused write (a full event, a limit, a taken item) reads the list again so the page shows what is true.
 */

const key = (owner: ReturnType<typeof useLiving>['owner'], part: string) => queryKeys.livingMoveIn(owner, 'community-life', part)

function useListMutation<V, T>(part: string, fn: (v: V) => Promise<T>) {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onSuccess: (answer) => queryClient.setQueryData(key(owner, part), answer),
    onError: () => void queryClient.invalidateQueries({ queryKey: key(owner, part) }),
  })
}

export function useEvents() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'events'), queryFn: ({ signal }) => getEvents(signal), select: (a) => a.data })
}
export const useRsvp = () => useListMutation('events', rsvpEvent)
export const useCancelRsvp = () => useListMutation('events', cancelRsvp)
export const useEventInterests = () => useListMutation('events', setEventInterests)

export function useAnnouncements() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'announcements'), queryFn: ({ signal }) => getAnnouncements(signal), select: (a) => a.data })
}

export function useBoard() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'board'), queryFn: ({ signal }) => getBoard(signal), select: (a) => a.data })
}
export const useAddPost = () => useListMutation('board', addPost)
export const useResolvePost = () => useListMutation('board', resolvePost)
export const useReportPost = () => useListMutation('board', reportPost)
export const useDemoApprovePost = () => useListMutation('board', demoApprovePost)

export function useClubs() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'clubs'), queryFn: ({ signal }) => getClubs(signal), select: (a) => a.data })
}
export const useJoinClub = () => useListMutation('clubs', joinClub)
export const useLeaveClub = () => useListMutation('clubs', leaveClub)

export function usePacking() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'packing'), queryFn: ({ signal }) => getPacking(signal), select: (a) => a.data })
}
export const useClaimItem = () => useListMutation('packing', claimPackingItem)
export const useReleaseItem = () => useListMutation('packing', releasePackingItem)

export function useBills() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'bills'), queryFn: ({ signal }) => getBills(signal), select: (a) => a.data })
}
export const useAddBill = () => useListMutation('bills', addBill)
export const useDeleteBill = () => useListMutation('bills', deleteBill)
