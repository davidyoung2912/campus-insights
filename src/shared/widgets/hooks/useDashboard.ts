import { useQuery } from '@tanstack/react-query'
import { getDashboard, type DashboardPage } from '../../api/endpoints'
import { queryKeys } from '../../api/queryKeys'
import { isApiError } from '../../api/errors'
import { useWorkspace } from '../../workspace/useWorkspace'
import { dashboardQuery } from '../logic/dashboardQuery'

/** One composite dashboard page for the context bar's selection. Waits until the selection exists; the key carries user, persona and filters. */
export function useDashboard(page: DashboardPage, override: Record<string, string> = {}) {
  const { owner, selection } = useWorkspace()
  const filters = selection ? { ...dashboardQuery(selection), ...override } : null
  const query = useQuery({
    queryKey: queryKeys.analytics(owner, `dashboard-${page}`, filters ?? {}),
    queryFn: ({ signal }) => getDashboard(page, filters ?? {}, signal),
    enabled: filters !== null,
  })
  return { query, selection, filters, errorCode: isApiError(query.error) ? query.error.code : query.error ? 'server' : undefined, reference: isApiError(query.error) ? query.error.reference : undefined }
}
