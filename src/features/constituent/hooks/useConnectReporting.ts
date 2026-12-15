import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getConnectObligations, getConnectPackages, getConnectScorecard, submitConnectEvidence } from '../../../shared/api/connectEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

/** The live scorecard under one agreement. Owned by the signed-in person; only asked for when the agreement permits it. */
export function useConnectScorecard(agreementId: string, relationshipId: string | undefined, enabled: boolean) {
  const userId = useSession()?.user.userId ?? ''
  return useQuery({
    queryKey: [...queryKeys.constituent({ userId, persona: null }, 'connect'), 'scorecard', agreementId, relationshipId ?? ''],
    queryFn: ({ signal }) => getConnectScorecard(agreementId, relationshipId, signal),
    enabled,
  })
}

/** The approved reporting packages under one agreement. */
export function useConnectPackages(agreementId: string, relationshipId: string | undefined, enabled: boolean) {
  const userId = useSession()?.user.userId ?? ''
  return useQuery({
    queryKey: [...queryKeys.constituent({ userId, persona: null }, 'connect'), 'packages', agreementId, relationshipId ?? ''],
    queryFn: ({ signal }) => getConnectPackages(agreementId, relationshipId, signal),
    enabled,
  })
}

/** The register, calendar and shared records under one agreement (CON4). */
export function useConnectObligations(agreementId: string, relationshipId: string | undefined, enabled: boolean) {
  const userId = useSession()?.user.userId ?? ''
  return useQuery({
    queryKey: [...queryKeys.constituent({ userId, persona: null }, 'connect'), 'obligations', agreementId, relationshipId ?? ''],
    queryFn: ({ signal }) => getConnectObligations(agreementId, relationshipId, signal),
    enabled,
  })
}

/** Submit evidence (a title and a reference code) for one obligation; the refreshed register comes back and replaces the cached one. */
export function useSubmitConnectEvidence(agreementId: string, relationshipId: string | undefined) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (a: { obligationCode: string; title: string; referenceCode: string }) =>
      submitConnectEvidence(agreementId, a.obligationCode, { title: a.title, referenceCode: a.referenceCode }, relationshipId),
    onSuccess: () => qc.invalidateQueries(),
  })
}
