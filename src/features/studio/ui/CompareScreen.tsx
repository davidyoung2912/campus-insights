import { useQueries } from '@tanstack/react-query'
import { Link } from 'react-router'
import { getDashboard } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useCompareTray } from '../../../shared/compare/useCompareTray'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ArrowLeftRight, PinOff } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { formatValue, type MetricUnit } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { compareChart } from '../logic/compareChart'

/** The pinned properties side by side, from each one's own property page. */
export default function CompareScreen() {
  const { owner, filters } = useWorkspace()
  const { pinned, toggle } = useCompareTray()
  const name = (id: string) => filters?.properties.find((p) => p.propertyId === id)?.propertyName ?? 'A property'
  const pages = useQueries({
    queries: pinned.map((propertyId) => ({
      queryKey: queryKeys.analytics(owner, 'compare', { propertyId }),
      queryFn: ({ signal }: { signal: AbortSignal }) => getDashboard('property', { propertyId }, signal),
    })),
  })
  const kpisOf = (i: number) => pages[i]?.data?.data.widgets.find((w) => w.kpis?.length)?.kpis ?? pages[i]?.data?.data.kpis ?? []
  const chart = compareChart(pinned.map((id, i) => ({ id, name: name(id), kpis: kpisOf(i) })))
  return (
    <>
      <PageHeader title="Compare" subtext="Your pinned properties side by side" icon={ArrowLeftRight} back />
      <div className="page">
        {pinned.length === 0 && <Card><p>Pin up to four properties from their pages, then compare them here.</p></Card>}
        {chart && <Card><ChartWidget chart={chart} headingLevel={2} asOfUtc={pages[0]?.data?.meta.asOfUtc} /></Card>}
        <div className="compare-grid">
          {pinned.map((id, i) => (
            <Card key={id}>
              <h2><Link to={`/performance/properties/${id}`}>{name(id)}</Link></h2>
              {pages[i]?.isError && <p role="alert">Not available.</p>}
              <dl>
                {kpisOf(i).map((k) => (
                  <div key={k.key}>
                    <dt className="muted">{k.title}</dt>
                    <dd>{k.metric.value === null || k.metric.value === undefined ? 'Not available' : formatValue(k.metric.value, k.metric.unit as MetricUnit)}</dd>
                  </div>
                ))}
              </dl>
              <Button icon={PinOff} variant="tertiary" onClick={() => toggle(id)}>Unpin {name(id)}</Button>
            </Card>
          ))}
        </div>
      </div>
    </>
  )
}
