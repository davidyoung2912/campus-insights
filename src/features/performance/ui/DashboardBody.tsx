import { useMemo } from 'react'
import { freshnessLabel } from '../../../shared/context/contextModel'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { TrustBadge } from '../../../shared/widgets/ui/TrustBadge'
import { WidgetFrame } from '../../../shared/widgets/ui/WidgetFrame'
import { WidgetRenderer } from '../../../shared/widgets/ui/WidgetRenderer'
import { applyComparison } from '../logic/dashboardQuery'
import type { useDashboard } from '../hooks/useDashboard'

/** The states and content of one composite dashboard page: loading, failure (an out-of-scope property reads as "not available to you"), then the widgets. */
export function DashboardBody({ result, label }: { result: ReturnType<typeof useDashboard>; label: string }) {
  const { query, selection, errorCode, reference } = result
  const envelope = query.data
  const dashboard = useMemo(() => (envelope && selection ? applyComparison(envelope.data, selection) : undefined), [envelope, selection])
  if (!selection || (query.isPending && !envelope)) return <PageLoading label={`Loading ${label}`} />
  if (query.isError) {
    const denied = errorCode === 'forbidden' || errorCode === 'notFound' || errorCode === 'unauthenticated'
    return <WidgetFrame state={denied ? 'unauthorized' : 'error'} errorCode={errorCode} reference={reference} now={query.errorUpdatedAt} onRetry={() => void query.refetch()}>{null}</WidgetFrame>
  }
  if (!envelope || !dashboard) return null
  return (
    <>
      <p className="meta-line">
        <TrustBadge status={envelope.meta.dataStatus} /> <span className="muted">{freshnessLabel(envelope.meta.dataStatus, envelope.meta.asOfUtc)}</span>
      </p>
      <WidgetRenderer dashboard={dashboard} dataStatus={envelope.meta.dataStatus} warnings={envelope.meta.warnings} asOfUtc={envelope.meta.asOfUtc} now={query.dataUpdatedAt} />
    </>
  )
}
