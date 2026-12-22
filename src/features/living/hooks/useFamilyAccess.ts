import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { assignLivingFamilyTask, withdrawLivingFamilyTask, createLivingFamilyInvitation, getLivingFamily, revokeLivingFamilyShare, updateLivingFamilyShare, withdrawLivingFamilyInvitation } from '../../../shared/api/familySharingEndpoints'
import { getResidentDelegates, nameResidentPickup, withdrawResidentPickup } from '../../../shared/api/familyDelegateEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { AssignFamilyTaskRequest, CreateFamilyShareRequest, FamilyShareData, UpdateFamilyShareRequest } from '../../../shared/api/types'
import { useLiving } from './livingContext'

/** The resident's reads and writes for "Family access" (FAM6). */

const useKey = () => queryKeys.livingMoveIn(useLiving().owner, 'family-access')

export function useFamilyAccess() {
  return useQuery({ queryKey: useKey(), queryFn: ({ signal }) => getLivingFamily(signal), select: (a) => a.data })
}

export function useInvite() {
  const qc = useQueryClient()
  const key = useKey()
  return useMutation({ mutationFn: (body: CreateFamilyShareRequest) => createLivingFamilyInvitation(body), onSuccess: () => qc.invalidateQueries({ queryKey: key }) })
}

export function useUpdateShare() {
  const qc = useQueryClient()
  const key = useKey()
  return useMutation({
    mutationFn: (v: { id: string; body: UpdateFamilyShareRequest }) => updateLivingFamilyShare(v.id, v.body),
    onSuccess: (answer) => qc.setQueryData(key, answer),
  })
}

export function useAssignTask() {
  const qc = useQueryClient()
  const key = useKey()
  return useMutation({
    mutationFn: (v: { id: string; body: AssignFamilyTaskRequest }) => assignLivingFamilyTask(v.id, v.body),
    onSuccess: (answer) => qc.setQueryData(key, answer),
  })
}

export function useWithdrawTask() {
  const qc = useQueryClient()
  const key = useKey()
  return useMutation({ mutationFn: (taskId: string) => withdrawLivingFamilyTask(taskId), onSuccess: (answer) => qc.setQueryData(key, answer) })
}

/** Stops an active access, or withdraws an invitation not yet accepted. */
export function useStopShare() {
  const qc = useQueryClient()
  const key = useKey()
  return useMutation({
    mutationFn: (s: FamilyShareData) => (s.kind === 'INVITATION' ? withdrawLivingFamilyInvitation(s.id) : revokeLivingFamilyShare(s.id)),
    onSuccess: (answer) => qc.setQueryData(key, answer),
  })
}

/** Delegate pickups and delay reports (FAM8). */
const useDelegateKey = () => queryKeys.livingMoveIn(useLiving().owner, 'family-delegates')

export function useResidentDelegates() {
  return useQuery({ queryKey: useDelegateKey(), queryFn: ({ signal }) => getResidentDelegates(signal), select: (a) => a.data, staleTime: 0 })
}

export function usePickupWrite() {
  const qc = useQueryClient()
  const key = useDelegateKey()
  return useMutation({
    mutationFn: (v: { shareId: string; itemCode: string } | { pickupId: string }) =>
      'pickupId' in v ? withdrawResidentPickup(v.pickupId) : nameResidentPickup(v.shareId, v.itemCode),
    onSuccess: (answer) => qc.setQueryData(key, answer),
  })
}
