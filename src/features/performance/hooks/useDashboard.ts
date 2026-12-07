import { useQuery } from '@tanstack/react-query'
import { getDashboard } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { isApiError } from '../../../shared/api/errors'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { dashboardQuery } from '../logic/dashboardQuery'

/** One composite dashboard page for the context bar's selection. Waits until the selection exists; the key carries user, persona and filters. */
export function useDashboard(page: 'leasing' | 'regional' | 'property', override: Record<string, string> = {}) {
  const { owner, selection } = useWorkspace()
  const filters = selection ? { ...dashboardQuery(selection), ...override } : null
  const query = useQuery({
    queryKey: queryKeys.analytics(owner, `dashboard-${page}`, filters ?? {}),
    queryFn: ({ signal }) => getDashboard(page, filters ?? {}, signal),
    enabled: filters !== null,
  })
  return { query, selection, errorCode: isApiError(query.error) ? query.error.code : query.error ? 'server' : undefined, reference: isApiError(query.error) ? query.error.reference : undefined }
}
