import { useQuery } from '@tanstack/react-query'
import { getConnectAgreements } from '../../../shared/api/connectEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

/** The signed-in partner person's own agreements for one relationship (a public id). The key is owned by the signed-in person, so another sign-in never sees it. */
export function useConnectAgreements(relationshipId: string | undefined) {
  const userId = useSession()?.user.userId ?? ''
  return useQuery({
    queryKey: [...queryKeys.constituent({ userId, persona: null }, 'connect'), 'agreements', relationshipId ?? ''],
    queryFn: ({ signal }) => getConnectAgreements(relationshipId, signal),
  })
}
