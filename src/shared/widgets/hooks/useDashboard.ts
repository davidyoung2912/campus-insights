import { useQuery } from '@tanstack/react-query'
import { getDashboard, type DashboardPage } from '../../api/endpoints'
import { queryKeys, type KeyOwner } from '../../api/queryKeys'
import { isApiError } from '../../api/errors'
import { useWorkspace } from '../../workspace/useWorkspace'
import { dashboardQuery } from '../logic/dashboardQuery'

/** The query behind one composite page, shared by a page that shows it and the Home board that borrows widgets from it, so each is read once. `null` filters means "not ready". */
export const dashboardOptions = (owner: KeyOwner, page: DashboardPage, filters: Record<string, string> | null) => ({
  queryKey: queryKeys.analytics(owner, `dashboard-${page}`, filters ?? {}),
  queryFn: ({ signal }: { signal: AbortSignal }) => getDashboard(page, filters ?? {}, signal),
  enabled: filters !== null,
})

/**
 * One composite dashboard page for the context bar's selection. Waits until the selection exists; the key carries user, persona and filters. A `standalone` page (ownership, legal, platform)
 * takes no scope filters, so it does not wait for the context bar and sends only the override. An `override` of null waits (the property page before a property is known).
 */
export function useDashboard(page: DashboardPage, override: Record<string, string> | null = {}, standalone = false) {
  const { owner, selection } = useWorkspace()
  const filters = override === null ? null : standalone ? override : selection ? { ...dashboardQuery(selection), ...override } : null
  const query = useQuery(dashboardOptions(owner, page, filters))
  return { query, selection, standalone, filters, errorCode: isApiError(query.error) ? query.error.code : query.error ? 'server' : undefined, reference: isApiError(query.error) ? query.error.reference : undefined }
}
