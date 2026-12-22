import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { createLivingFamilyInvitation, getLivingFamily, revokeLivingFamilyShare, updateLivingFamilyShare, withdrawLivingFamilyInvitation } from '../../../shared/api/familySharingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { CreateFamilyShareRequest, FamilyShareData, UpdateFamilyShareRequest } from '../../../shared/api/types'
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

/** Stops an active access, or withdraws an invitation not yet accepted. */
export function useStopShare() {
  const qc = useQueryClient()
  const key = useKey()
  return useMutation({
    mutationFn: (s: FamilyShareData) => (s.kind === 'INVITATION' ? withdrawLivingFamilyInvitation(s.id) : revokeLivingFamilyShare(s.id)),
    onSuccess: (answer) => qc.setQueryData(key, answer),
  })
}
