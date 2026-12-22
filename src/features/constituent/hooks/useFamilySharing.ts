import { useMutation, useQuery } from '@tanstack/react-query'
import { getFamilySharing, leaveFamilySharing } from '../../../shared/api/familySharingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

/** A supporter's or delegate's own access (FAM6). Never kept past the visit, so a stopped access is not shown from the cache. */
export function useFamilySharing(relationshipId: string | undefined) {
  const userId = useSession()?.user.userId ?? ''
  return useQuery({
    queryKey: [...queryKeys.constituent({ userId, persona: null }, 'family'), 'sharing', relationshipId ?? ''],
    queryFn: ({ signal }) => getFamilySharing(relationshipId, signal), select: (a) => a.data, retry: false, gcTime: 0,
  })
}

export const useLeaveFamilySharing = (relationshipId: string | undefined) => useMutation({ mutationFn: () => leaveFamilySharing(relationshipId) })
