import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { createFamilyInvitation, listFamilyInvitations, revokeFamilyInvitation } from '../../../shared/api/familyInvitationEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { CreateFamilyInvitationRequest } from '../../../shared/api/types'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** The staff support view of Campus Family invitations (reading it is audited on the server). */
export function useFamilyInvitations(enabled: boolean) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'family-invitations', {}), queryFn: ({ signal }) => listFamilyInvitations(signal), enabled })
}

export function useOfferFamilyInvitation() {
  const qc = useQueryClient()
  return useMutation({ mutationFn: (b: CreateFamilyInvitationRequest) => createFamilyInvitation(b), onSuccess: () => qc.invalidateQueries() })
}

export function useRevokeFamilyInvitation() {
  const qc = useQueryClient()
  return useMutation({ mutationFn: (id: string) => revokeFamilyInvitation(id), onSuccess: () => qc.invalidateQueries() })
}
