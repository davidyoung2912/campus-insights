import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  bookDeskTour, changeDeskTour, finishDeskNextStep, getDeskActivity, getDeskLead, getDeskQuality, getDeskShareCard, handleDeskEscalation, listDeskEscalations, listDeskLeads, listDeskTours,
  recordDeskContact, reviewDeskMatch, setDeskNextStep, setDeskOwner, shareDeskCard,
} from '../../../shared/api/leasingDeskEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DeskBookTourRequest, DeskHandleRequest, DeskInteractionRequest, DeskMatchRequest, DeskNextStepRequest, DeskOwnerRequest, DeskShareRequest, DeskStepDoneRequest, DeskTourChangeRequest } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'

/** The keys are owned by the signed-in person, so another person never reads them from the cache. */
function useDeskKey() {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'leasing'), 'desk'] as const
}

function useRead<T>(part: readonly string[], queryFn: (signal: AbortSignal) => Promise<T>, enabled = true) {
  return useQuery({ queryKey: [...useDeskKey(), ...part], queryFn: ({ signal }) => queryFn(signal), enabled, retry: false, staleTime: 0 })
}

export const useDeskLeads = () => useRead(['leads'], listDeskLeads)
export const useDeskLead = (leadId: string) => useRead(['lead', leadId], (s) => getDeskLead(leadId, s), !!leadId)
export const useDeskShareCard = (leadId: string, planCode: string) => useRead(['share', leadId, planCode], (s) => getDeskShareCard(leadId, planCode, s), !!leadId)
export const useDeskTours = () => useRead(['tours'], listDeskTours)
export const useDeskEscalations = () => useRead(['escalations'], listDeskEscalations)
export const useDeskActivity = () => useRead(['activity'], getDeskActivity)
export const useDeskQuality = () => useRead(['quality'], getDeskQuality)

/** A change to one lead moves it between lists, so every desk read is asked for again, whether the write worked or met a conflict. */
function useWrite<V>(fn: (v: V) => Promise<unknown>) {
  const qc = useQueryClient()
  const key = useDeskKey()
  return useMutation({ mutationFn: fn, onSettled: () => qc.invalidateQueries({ queryKey: key }) })
}

export const useDeskOwner = () => useWrite((v: { leadId: string; body: DeskOwnerRequest }) => setDeskOwner(v.leadId, v.body))
export const useDeskMatch = () => useWrite((v: { leadId: string; body: DeskMatchRequest }) => reviewDeskMatch(v.leadId, v.body))
export const useDeskContact = () => useWrite((v: { leadId: string; body: DeskInteractionRequest }) => recordDeskContact(v.leadId, v.body))
export const useDeskNextStep = () => useWrite((v: { leadId: string; body: DeskNextStepRequest }) => setDeskNextStep(v.leadId, v.body))
export const useDeskStepDone = () => useWrite((v: { leadId: string; body: DeskStepDoneRequest }) => finishDeskNextStep(v.leadId, v.body))
export const useDeskShare = () => useWrite((v: { leadId: string; body: DeskShareRequest }) => shareDeskCard(v.leadId, v.body))
export const useDeskBook = () => useWrite((v: { leadId: string; body: DeskBookTourRequest }) => bookDeskTour(v.leadId, v.body))
export const useDeskTourChange = () => useWrite((v: { bookingId: string; body: DeskTourChangeRequest }) => changeDeskTour(v.bookingId, v.body))
export const useDeskHandle = () => useWrite((v: { escalationId: string; body: DeskHandleRequest }) => handleDeskEscalation(v.escalationId, v.body))
