import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  completeDelegateTask, confirmContactVerification, getDeskDelegatePickups, releaseDeskDelegatePickup, reportDelegateDelay, setContactNotice, startContactVerification, withdrawDelegateDelay,
} from '../../../shared/api/familyDelegateEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { ReportFamilyDelayRequest } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'
import { useFamilyWrite } from './useFamilySupporter'

/** The delegate's and the Contacts pages' writes (FAM8). Each answer replaces what the page read. */

export const useDelegateTask = (relationshipId: string | undefined) =>
  useFamilyWrite(relationshipId, 'delegate-tasks', (taskId: string) => completeDelegateTask(taskId, relationshipId))

export const useDelegateDelay = (relationshipId: string | undefined) =>
  useFamilyWrite(relationshipId, 'delegate-delay', (body: ReportFamilyDelayRequest | null) => (body ? reportDelegateDelay(body, relationshipId) : withdrawDelegateDelay(relationshipId)))

export const useVerification = (relationshipId: string | undefined) =>
  useFamilyWrite(relationshipId, 'contact-verification', (v: { phone: string } | { code: string }) =>
    'phone' in v ? startContactVerification(v, relationshipId) : confirmContactVerification(v, relationshipId))

export const useNoticeChoice = (relationshipId: string | undefined) =>
  useFamilyWrite(relationshipId, 'contact-notices', (v: { category: string; enabled: boolean; channel: string }) =>
    setContactNotice(v.category, { enabled: v.enabled, channel: v.channel }, relationshipId))

function useDeskKey() {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'living'), 'delegate-pickups'] as const
}

export function useDeskDelegatePickups() {
  return useQuery({ queryKey: useDeskKey(), queryFn: ({ signal }) => getDeskDelegatePickups(signal), select: (a) => a.data, retry: false, staleTime: 0 })
}

export function useReleaseDelegatePickup() {
  const qc = useQueryClient()
  const key = useDeskKey()
  return useMutation({ mutationFn: releaseDeskDelegatePickup, onSuccess: (r) => qc.setQueryData(key, r) })
}
