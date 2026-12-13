import { useMinimumDuration } from '../../hooks/useMinimumDuration'
import { useEffect, useMemo, type ReactNode } from 'react'
import { pageFigures } from '../../tools/pageFigures'
import { asOfText } from '../../context/contextModel'
import { trustFor } from '../logic/trust'
import { useWorkspace } from '../../workspace/useWorkspace'
import { Button } from '../../ui/Button'
import { PageLoading } from '../../ui/Skeleton'
import { TrustBadge } from './TrustBadge'
import { WidgetFrame } from './WidgetFrame'
import { WidgetRenderer } from './WidgetRenderer'
import { ChartLinkProvider } from './ChartLinkProvider'
import { ExportBar } from './ExportBar'
import { TableExportContext } from './ExportContext'
import type { DashboardPage } from '../../api/endpoints'
import { applyComparison } from '../logic/dashboardQuery'
import type { DashboardData } from '../../api/types'
import type { useDashboard } from '../hooks/useDashboard'
import { List } from '../../ui/icons'

/** The states and content of one composite dashboard page: loading, failure (an out-of-scope property reads as "not available to you"), then the widgets. */
/** `render` lets a screen draw the widgets itself (the Home board) after the comparison choice is applied; the states, notice and trust line stay here. */
export function DashboardBody({ result, label, render, exportPage, extras, sectionScope }: { result: ReturnType<typeof useDashboard>; label: string; render?: (d: DashboardData) => ReactNode; exportPage?: DashboardPage; extras?: Readonly<Record<string, ReactNode>>; sectionScope?: string }) {
  const { query, selection, standalone, errorCode, reference, filters } = result
  const envelope = query.data
  const { filters: contextData, setSelection } = useWorkspace()
  const focused = !standalone && selection?.propertyId ? contextData?.properties.find((p) => p.propertyId === selection.propertyId) : undefined
  const region = selection?.regionId ? contextData?.regions.find((r) => r.regionId === selection.regionId)?.regionName : undefined
  const dashboard = useMemo(() => {
    if (!envelope || (!selection && !standalone)) return undefined
    return selection ? applyComparison(envelope.data, selection) : envelope.data
  }, [envelope, selection, standalone])
  const loading = useMinimumDuration((!selection && !standalone) || (query.isPending && !envelope))
  const meta = envelope?.meta
  useEffect(() => (meta ? pageFigures.report({ status: { dataStatus: meta.dataStatus, asOfUtc: meta.asOfUtc, warnings: meta.warnings ?? [] } }) : undefined), [meta])
  if (loading) return <PageLoading label={`Loading ${label}`} />
  if (query.isError) {
    const denied = errorCode === 'forbidden' || errorCode === 'notFound' || errorCode === 'unauthenticated'
    return <WidgetFrame state={denied ? 'unauthorized' : 'error'} errorCode={errorCode} reference={reference} now={query.errorUpdatedAt} onRetry={() => void query.refetch()}>{null}</WidgetFrame>
  }
  if (!envelope || !dashboard) return null
  const asOf = asOfText(envelope.meta.asOfUtc)
  return (
    <>
      {focused && selection && (
        <div className="focus-notice" role="status">
          <span>Showing <strong>{focused.propertyName}</strong> only.</span>
          <Button icon={List} variant="secondary" onClick={() => setSelection({ ...selection, propertyId: undefined })}>{region ? `Show all properties in ${region}` : 'Show all properties'}</Button>
        </div>
      )}
      <p className="meta-line">
        <TrustBadge status={envelope.meta.dataStatus} />{' '}
        <span className="muted">{trustFor(envelope.meta.dataStatus).explain}{asOf ? ` Figures as of ${asOf}.` : ''}</span>
      </p>
      {exportPage && filters && <ExportBar page={exportPage} widgets={dashboard.widgets} filters={filters} asOf={(envelope.meta.asOfUtc ?? '').slice(0, 10)} />}
      <ChartLinkProvider>
      <TableExportContext.Provider value={exportPage && filters ? { page: exportPage, filters, asOf: (envelope.meta.asOfUtc ?? '').slice(0, 10) } : null}>
        {render ? render(dashboard) : <WidgetRenderer dashboard={dashboard} dataStatus={envelope.meta.dataStatus} warnings={envelope.meta.warnings} asOfUtc={envelope.meta.asOfUtc} now={query.dataUpdatedAt} onReload={() => void query.refetch()} reloading={query.isFetching} extras={extras} sectionScope={sectionScope} />}
      </TableExportContext.Provider>
      </ChartLinkProvider>
    </>
  )
}
