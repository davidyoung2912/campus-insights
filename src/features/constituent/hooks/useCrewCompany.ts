import { useQuery } from '@tanstack/react-query'
import { getCrewCompany } from '../../../shared/api/crewEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

/** The signed-in vendor person's own company for one relationship (a public id). The key is owned by the signed-in person, so another sign-in never sees it. */
export function useCrewCompany(relationshipId: string | undefined) {
  const userId = useSession()?.user.userId ?? ''
  return useQuery({
    queryKey: [...queryKeys.constituent({ userId, persona: null }, 'crew'), 'company', relationshipId ?? ''],
    queryFn: ({ signal }) => getCrewCompany(relationshipId, signal),
  })
}
