import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { actOnReadiness, bookArrival, cancelArrival, getArrival, getInspection, getReadiness, saveInspectionArea, submitInspection } from '../../../shared/api/livingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { InspectionSaveRequest, ReadinessActRequest } from '../../../shared/api/types'
import { useLiving } from './livingContext'

/**
 * Move-in reads and writes for the signed-in resident (Campus Living CL8). The server decides what is allowed and works out progress; these hooks fetch and keep the cache in step.
 * Every key starts with the resident, so one person's checklist can never answer another's. A write replaces the cached answer with the one the server sent back.
 */

export function useReadiness() {
  const { owner } = useLiving()
  return useQuery({ queryKey: queryKeys.livingMoveIn(owner, 'readiness'), queryFn: ({ signal }) => getReadiness(signal), select: (a) => a.data })
}

export function useReadinessAct() {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (v: { itemCode: string; body: ReadinessActRequest }) => actOnReadiness(v.itemCode, v.body),
    onSuccess: (answer) => queryClient.setQueryData(queryKeys.livingMoveIn(owner, 'readiness'), answer),
  })
}

export function useArrival() {
  const { owner } = useLiving()
  return useQuery({ queryKey: queryKeys.livingMoveIn(owner, 'arrival'), queryFn: ({ signal }) => getArrival(signal), select: (a) => a.data })
}

export function useBookArrival() {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (slotId: string) => bookArrival(slotId),
    onSuccess: (answer) => queryClient.setQueryData(queryKeys.livingMoveIn(owner, 'arrival'), answer),
    // A full slot is a 409: read the slots again so the page shows what is left.
    onError: () => void queryClient.invalidateQueries({ queryKey: queryKeys.livingMoveIn(owner, 'arrival') }),
  })
}

export function useCancelArrival() {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: () => cancelArrival(), onSuccess: (answer) => queryClient.setQueryData(queryKeys.livingMoveIn(owner, 'arrival'), answer) })
}

export function useInspection() {
  const { owner } = useLiving()
  return useQuery({ queryKey: queryKeys.livingMoveIn(owner, 'inspection'), queryFn: ({ signal }) => getInspection(signal), select: (a) => a.data })
}

export function useSaveInspectionArea() {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (v: { areaCode: string; body: InspectionSaveRequest }) => saveInspectionArea(v.areaCode, v.body),
    onSuccess: (answer) => queryClient.setQueryData(queryKeys.livingMoveIn(owner, 'inspection'), answer),
  })
}

/** Submitting records the inspection milestone, which can move the lease phase on, so the resident's own record is read again. */
export function useSubmitInspection() {
  const { owner, refetch } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => submitInspection(),
    onSuccess: (answer) => {
      queryClient.setQueryData(queryKeys.livingMoveIn(owner, 'inspection'), answer)
      refetch()
    },
  })
}
