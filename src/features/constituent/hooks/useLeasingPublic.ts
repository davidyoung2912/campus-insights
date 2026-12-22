import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { cancelLeasingTour, createLeasingLead, createLeasingQuestion, createLeasingTour, findLeasingTour, getLeasingLeadChallenge, listLeasingTourSlots, rescheduleLeasingTour, listLeasingAnswers, getLeasingProperty, listLeasingProperties, getLeasingListingFees } from '../../../shared/api/leasingPublicEndpoints'
import type { CreateLeasingLeadRequest, CreateLeasingQuestionRequest, CreateTourRequest, RescheduleTourRequest } from '../../../shared/api/types'

/** Public content: the same for everyone, so the key holds no person. Nothing is kept beyond the page's own cache. */
export function useLeasingProperties() {
  return useQuery({ queryKey: ['leasing-public', 'properties'], queryFn: ({ signal }) => listLeasingProperties(signal), staleTime: 60_000 })
}

export function useLeasingProperty(propertyId: string | null) {
  return useQuery({ queryKey: ['leasing-public', 'property', propertyId ?? ''], queryFn: ({ signal }) => getLeasingProperty(propertyId!, signal), enabled: !!propertyId, retry: false })
}

export function useListingFees(propertyId: string) {
  return useQuery({ queryKey: ['leasing-public', 'fees', propertyId], queryFn: ({ signal }) => getLeasingListingFees(propertyId, signal), staleTime: 60_000, retry: false })
}

/** A fresh simulated bot check each time the form opens; never cached, so a token is not reused. */
export function useLeadChallenge(enabled: boolean) {
  return useQuery({ queryKey: ['leasing-public', 'challenge'], queryFn: ({ signal }) => getLeasingLeadChallenge(signal), enabled, staleTime: 0, gcTime: 0, refetchOnWindowFocus: false })
}

export function useSubmitLead() {
  return useMutation({ mutationFn: (b: CreateLeasingLeadRequest) => createLeasingLead(b) })
}

/** The approved answers are fixed text, the same for everyone. */
export function useLeasingAnswers() {
  return useQuery({ queryKey: ['leasing-public', 'answers'], queryFn: ({ signal }) => listLeasingAnswers(signal), staleTime: 300_000 })
}

export function useSubmitQuestion() {
  return useMutation({ mutationFn: (b: CreateLeasingQuestionRequest) => createLeasingQuestion(b) })
}

/** Tour times change as places are taken, so they are always asked for again when the page opens. */
export function useTourSlots(propertyId: string | null) {
  return useQuery({ queryKey: ['leasing-public', 'tour-slots', propertyId ?? ''], queryFn: ({ signal }) => listLeasingTourSlots(propertyId!, signal), enabled: !!propertyId, staleTime: 0, retry: false })
}

/** Every change to a booking refreshes the offered times, so a place just taken or freed shows at once. */
export function useBookTour() {
  const qc = useQueryClient()
  return useMutation({ mutationFn: (b: CreateTourRequest) => createLeasingTour(b), onSettled: () => void qc.invalidateQueries({ queryKey: ['leasing-public', 'tour-slots'] }) })
}

export function useFindTour() {
  return useMutation({ mutationFn: (v: { reference: string; email: string }) => findLeasingTour(v.reference, v.email) })
}

export function useRescheduleTour() {
  const qc = useQueryClient()
  return useMutation({ mutationFn: (v: { reference: string; body: RescheduleTourRequest }) => rescheduleLeasingTour(v.reference, v.body), onSettled: () => void qc.invalidateQueries({ queryKey: ['leasing-public', 'tour-slots'] }) })
}

export function useCancelTour() {
  const qc = useQueryClient()
  return useMutation({ mutationFn: (v: { reference: string; email: string }) => cancelLeasingTour(v.reference, v.email), onSettled: () => void qc.invalidateQueries({ queryKey: ['leasing-public', 'tour-slots'] }) })
}
