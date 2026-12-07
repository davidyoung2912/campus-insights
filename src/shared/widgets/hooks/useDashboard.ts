import { useQuery } from '@tanstack/react-query'
import { getDashboard, type DashboardPage } from '../../api/endpoints'
import { queryKeys } from '../../api/queryKeys'
import { isApiError } from '../../api/errors'
import { useWorkspace } from '../../workspace/useWorkspace'
import { dashboardQuery } from '../logic/dashboardQuery'

/**
 * One composite dashboard page for the context bar's selection. Waits until the selection exists; the key carries user, persona and filters. A `standalone` page (ownership and legal) takes no
 * scope filters, so it does not wait for the context bar and sends only the override.
 */
export function useDashboard(page: DashboardPage, override: Record<string, string> = {}, standalone = false) {
  const { owner, selection } = useWorkspace()
  const filters = standalone ? override : selection ? { ...dashboardQuery(selection), ...override } : null
  const query = useQuery({
    queryKey: queryKeys.analytics(owner, `dashboard-${page}`, filters ?? {}),
    queryFn: ({ signal }) => getDashboard(page, filters ?? {}, signal),
    enabled: filters !== null,
  })
  return { query, selection, standalone, filters, errorCode: isApiError(query.error) ? query.error.code : query.error ? 'server' : undefined, reference: isApiError(query.error) ? query.error.reference : undefined }
}
