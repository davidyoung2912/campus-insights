import { useQueries } from '@tanstack/react-query'
import type { DashboardPage } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import { dashboardOptions } from '../../../shared/widgets/hooks/useDashboard'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { isStandalone, type HomeDashboard } from '../logic/home'

/** The other pages the board borrows widgets from, each read once with its own page's filters. */
export function useBorrowedPages(pages: readonly string[], propertyId: string | undefined) {
  const { owner, selection } = useWorkspace()
  const filtersFor = (page: DashboardPage): Record<string, string> | null => {
    if (isStandalone(page as HomeDashboard)) return {}
    if (!selection) return null
    if (page !== 'property') return dashboardQuery(selection)
    return propertyId ? { ...dashboardQuery(selection), propertyId } : null
  }
  const results = useQueries({ queries: pages.map((p) => dashboardOptions(owner, p as DashboardPage, filtersFor(p as DashboardPage))) })
  return new Map(pages.map((page, i) => {
    const query = results[i]!
    const error = query.error
    return [page, { query, errorCode: isApiError(error) ? error.code : error ? 'server' : undefined, reference: isApiError(error) ? error.reference : undefined }]
  }))
}
