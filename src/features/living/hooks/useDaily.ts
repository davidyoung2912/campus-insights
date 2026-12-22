import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { addGuest, addRequest, advanceRequest, bookAmenity, cancelAmenityBooking, cancelGuest, collectPackage, getAmenities, getBalance, getGuests, getPackages, getRequests, rateRequest, addRequestNote, reportStillNotFixed, reportPackageIssue, joinAmenityWaitlist, leaveAmenityWaitlist } from '../../../shared/api/livingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useLiving } from './livingContext'

/**
 * The daily routine's reads and writes for the signed-in resident (Campus Living CL9). Every key starts with the resident. A write replaces the cached answer with the one the server
 * sent back, so the page never shows a stale list; a refused write (a full time, a limit) reads the list again so the page shows what is left.
 */

const key = (owner: ReturnType<typeof useLiving>['owner'], part: string) => queryKeys.livingMoveIn(owner, 'daily', part)

export function useBalance() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'balance'), queryFn: ({ signal }) => getBalance(signal), select: (a) => a.data })
}

export function useRequests() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'requests'), queryFn: ({ signal }) => getRequests(signal), select: (a) => a.data })
}

function useListMutation<V, T>(part: string, fn: (v: V) => Promise<T>) {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onSuccess: (answer) => queryClient.setQueryData(key(owner, part), answer),
    onError: () => void queryClient.invalidateQueries({ queryKey: key(owner, part) }),
  })
}

export const useAddRequest = () => useListMutation('requests', addRequest)
export const useAdvanceRequest = () => useListMutation('requests', advanceRequest)
export const useRateRequest = () => useListMutation('requests', (v: { id: string; rating: number; note?: string }) => rateRequest(v.id, { rating: v.rating, note: v.note }))

export const useAddRequestNote = () => useListMutation('requests', (v: { id: string; kind: string; text: string }) => addRequestNote(v.id, { kind: v.kind, text: v.text }))
export const useStillNotFixed = () => useListMutation('requests', (v: { id: string; reason: string }) => reportStillNotFixed(v.id, { reason: v.reason }))
export const useReportPackage = () => useListMutation('packages', (v: { id: string; code: string; note?: string }) => reportPackageIssue(v.id, { code: v.code, note: v.note }))
export const useJoinWaitlist = () => useListMutation('amenities', joinAmenityWaitlist)
export const useLeaveWaitlist = () => useListMutation('amenities', leaveAmenityWaitlist)

export function usePackages() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'packages'), queryFn: ({ signal }) => getPackages(signal), select: (a) => a.data })
}
export const useCollectPackage = () => useListMutation('packages', collectPackage)

export function useGuests() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'guests'), queryFn: ({ signal }) => getGuests(signal), select: (a) => a.data })
}
export const useAddGuest = () => useListMutation('guests', addGuest)
export const useCancelGuest = () => useListMutation('guests', cancelGuest)

export function useAmenities() {
  const { owner } = useLiving()
  return useQuery({ queryKey: key(owner, 'amenities'), queryFn: ({ signal }) => getAmenities(signal), select: (a) => a.data })
}
export const useBookAmenity = () => useListMutation('amenities', bookAmenity)
export const useCancelAmenityBooking = () => useListMutation('amenities', cancelAmenityBooking)
