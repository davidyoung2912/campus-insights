import { useMinimumDuration } from '../../hooks/useMinimumDuration'
import { useEffect, useMemo } from 'react'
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

/** The states and content of one composite dashboard page: loading, failure (an out-of-scope property reads as "not available to you"), then the widgets. */
/** `arrange` lets a screen choose and order the widgets (a persona's configured set) after the comparison choice is applied. */
export function DashboardBody({ result, label, arrange, exportPage, scorecard }: { result: ReturnType<typeof useDashboard>; label: string; arrange?: (d: DashboardData) => DashboardData; exportPage?: DashboardPage; scorecard?: boolean }) {
  const { query, selection, standalone, errorCode, reference, filters } = result
  const envelope = query.data
  const { filters: contextData, setSelection } = useWorkspace()
  const focused = !standalone && selection?.propertyId ? contextData?.properties.find((p) => p.propertyId === selection.propertyId) : undefined
  const region = selection?.regionId ? contextData?.regions.find((r) => r.regionId === selection.regionId)?.regionName : undefined
  const dashboard = useMemo(() => {
    if (!envelope || (!selection && !standalone)) return undefined
    const compared = selection ? applyComparison(envelope.data, selection) : envelope.data
    return arrange ? arrange(compared) : compared
  }, [envelope, selection, standalone, arrange])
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
          <Button variant="secondary" onClick={() => setSelection({ ...selection, propertyId: undefined })}>{region ? `Show all properties in ${region}` : 'Show all properties'}</Button>
        </div>
      )}
      <p className="meta-line">
        <TrustBadge status={envelope.meta.dataStatus} />{' '}
        <span className="muted">{trustFor(envelope.meta.dataStatus).explain}{asOf ? ` Figures as of ${asOf}.` : ''}</span>
      </p>
      {exportPage && filters && <ExportBar page={exportPage} widgets={dashboard.widgets} filters={filters} asOf={(envelope.meta.asOfUtc ?? '').slice(0, 10)} />}
      <ChartLinkProvider>
      <TableExportContext.Provider value={exportPage && filters ? { page: exportPage, filters, asOf: (envelope.meta.asOfUtc ?? '').slice(0, 10) } : null}>
        <WidgetRenderer scorecard={scorecard} dashboard={dashboard} dataStatus={envelope.meta.dataStatus} warnings={envelope.meta.warnings} asOfUtc={envelope.meta.asOfUtc} now={query.dataUpdatedAt} onReload={() => void query.refetch()} reloading={query.isFetching} />
      </TableExportContext.Provider>
      </ChartLinkProvider>
    </>
  )
}
