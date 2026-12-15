import { useQuery } from '@tanstack/react-query'
import { getConnectPropertySummary } from '../../../shared/api/connectEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

/** The property summary under one agreement. Owned by the signed-in person, so another sign-in never sees it. Only asked for when the agreement permits it. */
export function useConnectSummary(agreementId: string, relationshipId: string | undefined, enabled: boolean) {
  const userId = useSession()?.user.userId ?? ''
  return useQuery({
    queryKey: [...queryKeys.constituent({ userId, persona: null }, 'connect'), 'summary', agreementId, relationshipId ?? ''],
    queryFn: ({ signal }) => getConnectPropertySummary(agreementId, relationshipId, signal),
    enabled,
  })
}
