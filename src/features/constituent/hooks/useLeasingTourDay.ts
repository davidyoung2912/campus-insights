import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import * as api from '../../../shared/api/leasingTourDayEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

/** The keys are owned by the signed-in person, so another person never reads them from the cache. */
function useKey() {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'leasing'), 'tour-day'] as const
}

export function useTourDay(date: string) {
  return useQuery({ queryKey: [...useKey(), date], queryFn: ({ signal }) => api.getTourDay(date, signal), retry: false, staleTime: 0 })
}

export function useSelfGuided() {
  const signedIn = !!useSession()
  return useQuery({ queryKey: [...useKey(), 'self'], queryFn: ({ signal }) => api.getSelfGuided(signal), enabled: signedIn, retry: false, staleTime: 0 })
}

/** A change moves a tour between lists and days, so every day is asked for again, whether the write worked or met a conflict. */
function useWrite<V>(fn: (v: V) => Promise<unknown>) {
  const qc = useQueryClient()
  const key = useKey()
  return useMutation({ mutationFn: fn, onSettled: () => qc.invalidateQueries({ queryKey: key }) })
}

type Body<F extends (...a: never[]) => unknown> = Parameters<F> extends [string, infer B] ? { id: string; body: B } : never

export const useCheckIn = () => useWrite((v: Body<typeof api.checkInTour>) => api.checkInTour(v.id, v.body))
export const useWalkIn = () => useWrite(api.addWalkIn)
export const useAssignHost = () => useWrite((v: Body<typeof api.assignTourHost>) => api.assignTourHost(v.id, v.body))
export const useTourOutcome = () => useWrite((v: Body<typeof api.recordTourDayOutcome>) => api.recordTourDayOutcome(v.id, v.body))
export const useCredential = () => useWrite((v: Body<typeof api.changeTourCredential>) => api.changeTourCredential(v.id, v.body))
export const useReadiness = () => useWrite(api.saveTourReadiness)
export const useTourMessage = () => useWrite((v: Body<typeof api.recordTourMessage>) => api.recordTourMessage(v.id, v.body))
export const useTourMove = () => useWrite((v: Body<typeof api.moveTourBooking>) => api.moveTourBooking(v.id, v.body))
export const useRaiseException = () => useWrite((v: Body<typeof api.raiseTourException>) => api.raiseTourException(v.id, v.body))
export const useCloseException = () => useWrite((v: Body<typeof api.closeTourException>) => api.closeTourException(v.id, v.body))
export const useCloseDay = () => useWrite(api.closeTourDay)
