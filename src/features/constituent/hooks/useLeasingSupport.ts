import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  askLeasingCallback, confirmLeasingFamily, createLeasingShare, estimateLeasingCosts, getLeasingSupport, getSupportProperty, listLeasingShares, revokeAllLeasingShares, revokeLeasingShare,
  saveLeasingShareNotes, saveSupporterParty, saveSupporterPreferences,
} from '../../../shared/api/leasingSupportEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { CallbackRequest, CreateShareRequest, Envelope, SupporterPartyRequest } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'

/** The keys are owned by the signed-in person, so another person never reads them from the cache. */
function useOwnKey(part: string) {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'leasing'), part] as const
}

export function useLeasingShares() {
  return useQuery({ queryKey: useOwnKey('shares'), queryFn: ({ signal }) => listLeasingShares(signal), retry: false, staleTime: 0 })
}

export function useSupporterHome() {
  return useQuery({ queryKey: useOwnKey('support'), queryFn: ({ signal }) => getLeasingSupport(signal), retry: false, staleTime: 0 })
}

/** Every write answers with the refreshed page, which replaces the cached one. */
function useWrite<V, T>(part: string, fn: (v: V) => Promise<Envelope<T>>) {
  const qc = useQueryClient()
  const key = useOwnKey(part)
  return useMutation({ mutationFn: fn, onSuccess: (r) => qc.setQueryData(key, r) })
}

export const useCreateShare = () => useWrite('shares', (b: CreateShareRequest) => createLeasingShare(b))
export const useShareNotes = () => useWrite('shares', (v: { shareId: string; notes: string }) => saveLeasingShareNotes(v.shareId, v.notes))
export const useRevokeShare = () => useWrite('shares', (shareId: string) => revokeLeasingShare(shareId))
export const useRevokeAllShares = () => useWrite('shares', () => revokeAllLeasingShares())
export const useConfirmFamily = () => useWrite('shares', (shareId: string) => confirmLeasingFamily(shareId))
export const useSaveParty = () => useWrite('support', (v: { shareId: string; body: SupporterPartyRequest }) => saveSupporterParty(v.shareId, v.body))
export const useAskCallback = () => useWrite('support', (b: CallbackRequest) => askLeasingCallback(b))
export const useSaveSupporterPreferences = () => useWrite('support', (v: { categories: string[]; channel: string }) => saveSupporterPreferences(v.categories, v.channel))

export function useSupportProperty(propertyId: string) {
  return useQuery({ queryKey: [...useOwnKey('support-property'), propertyId], queryFn: ({ signal }) => getSupportProperty(propertyId, signal), enabled: !!propertyId, retry: false })
}

export function useCostEstimate(propertyId: string, planCode: string, months: number, parking: boolean, pet: boolean) {
  return useQuery({
    queryKey: [...useOwnKey('costs'), propertyId, planCode, months, parking, pet],
    queryFn: ({ signal }) => estimateLeasingCosts(propertyId, planCode, months, parking, pet, signal),
    enabled: !!propertyId && !!planCode && months > 0,
    retry: false,
  })
}
