import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  confirmLeasingVerification, forgetLeasingDetails, getLeasingProspect, listLeasingProspectTours, noteLeasingPlace, saveLeasingPreferences, handOffLeasingApplication, removeLeasingPlace, reportLeasingApplication, saveLeasingContact, saveLeasingPlace, startLeasingVerification,
} from '../../../shared/api/leasingProspectEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { ContactChoicesRequest, Envelope, ProspectData } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'

function useOwnKey() {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'leasing'), 'prospect'] as const
}

/** The signed-in prospect's own page. The key is owned by the signed-in person, so another person never reads it from the cache. */
export function useLeasingProspect(enabled = true) {
  const key = useOwnKey()
  return useQuery({ queryKey: key, queryFn: ({ signal }) => getLeasingProspect(signal), enabled, retry: false })
}

/** Every write answers with the refreshed page, which replaces the cached one. */
function useWrite<V>(fn: (v: V) => Promise<Envelope<ProspectData>>) {
  const qc = useQueryClient()
  const key = useOwnKey()
  return useMutation({ mutationFn: fn, onSuccess: (r) => qc.setQueryData(key, r) })
}

export const useStartVerification = () => useMutation({ mutationFn: (v: { channel: 'EMAIL' | 'PHONE'; phone?: string }) => startLeasingVerification(v.channel, v.phone) })
export const useConfirmVerification = () => useWrite((v: { channel: 'EMAIL' | 'PHONE'; code: string }) => confirmLeasingVerification(v.channel, v.code))
export const useSaveContact = () => useWrite((b: ContactChoicesRequest) => saveLeasingContact(b))
export const useSavePlace = () => useWrite((propertyId: string) => saveLeasingPlace(propertyId))
export const useRemovePlace = () => useWrite((propertyId: string) => removeLeasingPlace(propertyId))
export const useNotePlace = () => useWrite((v: { propertyId: string; label: string | null; note: string | null }) => noteLeasingPlace(v.propertyId, v.label, v.note))
export const useSavePreferences = () => useWrite((v: { marketingOptIn: boolean; preferredTerm: string | null }) => saveLeasingPreferences(v.marketingOptIn, v.preferredTerm))
export const useForgetDetails = () => useWrite(() => forgetLeasingDetails())

/** The tours booked with the signed-in person's verified address. Kept under the person's own key. */
export function useLeasingProspectTours(enabled: boolean) {
  const key = useOwnKey()
  return useQuery({ queryKey: [...key, 'tours'], queryFn: ({ signal }) => listLeasingProspectTours(signal), enabled, retry: false, staleTime: 0 })
}

export const useHandOff = () => useWrite((propertyId: string | null) => handOffLeasingApplication(propertyId))
export const useReportApplication = () => useWrite((v: { id: string; status: string }) => reportLeasingApplication(v.id, v.status))
