import { useMutation, useQuery } from '@tanstack/react-query'
import { createLeasingLead, getLeasingLeadChallenge, getLeasingProperty, listLeasingProperties } from '../../../shared/api/leasingPublicEndpoints'
import type { CreateLeasingLeadRequest } from '../../../shared/api/types'

/** Public content: the same for everyone, so the key holds no person. Nothing is kept beyond the page's own cache. */
export function useLeasingProperties() {
  return useQuery({ queryKey: ['leasing-public', 'properties'], queryFn: ({ signal }) => listLeasingProperties(signal), staleTime: 60_000 })
}

export function useLeasingProperty(propertyId: string | null) {
  return useQuery({ queryKey: ['leasing-public', 'property', propertyId ?? ''], queryFn: ({ signal }) => getLeasingProperty(propertyId!, signal), enabled: !!propertyId, retry: false })
}

/** A fresh simulated bot check each time the form opens; never cached, so a token is not reused. */
export function useLeadChallenge(enabled: boolean) {
  return useQuery({ queryKey: ['leasing-public', 'challenge'], queryFn: ({ signal }) => getLeasingLeadChallenge(signal), enabled, staleTime: 0, gcTime: 0, refetchOnWindowFocus: false })
}

export function useSubmitLead() {
  return useMutation({ mutationFn: (b: CreateLeasingLeadRequest) => createLeasingLead(b) })
}
