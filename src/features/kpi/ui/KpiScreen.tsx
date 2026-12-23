import { useReportFigures } from '../../../shared/tools/useReportFigures'
import { useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router'
import { getKpiDetail, listActions, listExceptions } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { KpiDetailData } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Gauge, ListChecks, RotateCcw } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { formatValue, isNumber, NOT_AVAILABLE } from '../../../shared/widgets/logic/format'
import { ownerName, yardstickBadge } from '../../../shared/widgets/logic/yardstick'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { TrustBadge } from '../../../shared/widgets/ui/TrustBadge'
import { YardstickLine } from '../../../shared/widgets/ui/YardstickLine'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { relatedWork, trendChart } from '../logic/kpiPage'
import { SectionedPage } from '../../../shared/sections/SectionedPage'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { AskFigureButton } from '../../../shared/ask/AskFigure'
import { NotesPanel } from '../../../shared/notes/ui/NotesPanel'
import { Picture } from '../../../shared/visual/ui/Picture'
import { targetGauge } from '../logic/pictures'
import { KpiSkyline } from './KpiSkyline'

/** One measure: where it stands, how it has moved, which properties are behind it, what it means and what is being done about it. */
export default function KpiScreen() {
  const { metricCode = '' } = useParams()
  const { owner, selection, usesContext, user } = useWorkspace()
  const filters = !usesContext ? {} : selection ? dashboardQuery(selection) : null
  const detail = useQuery({
    queryKey: queryKeys.analytics(owner, `kpi-${metricCode}`, filters ?? {}),
    queryFn: ({ signal }) => getKpiDetail(metricCode, filters ?? {}, signal),
    enabled: filters !== null && !!user,
    retry: false,
  })
  const data = detail.data?.data
  useReportFigures(detail.data)
  const header = <PageHeader title={data?.definition.name ?? 'Measure'} subtext="Where it stands and what is behind it" icon={Gauge} back />
  if (detail.isError) {
    const gone = isApiError(detail.error) && (detail.error.code === 'notFound' || detail.error.code === 'forbidden')
    return (
      <>
        {header}
        <div className="page">
          <Card info><p role="alert">{gone ? 'That is not available to you.' : 'This measure could not be loaded.'}</p>{!gone && <Button icon={RotateCcw} variant="secondary" onClick={() => void detail.refetch()}>Try again</Button>}</Card>
        </div>
      </>
    )
  }
  if (!data) return <>{header}<PageLoading label="Loading the measure" /></>
  const m = data.metric
  const chart = trendChart(data)
  const gauge = targetGauge(data)
  return (
    <>
      {header}
      <div className="page">
        <SectionedPage page="kpi" items={[
          { id: 'overview', title: 'Where it stands', icon: 'overview', node: (
            <>
        {m && (
          <Card>
            <p className="kpi__value">{isNumber(m.value) ? money(m.value, m.unit, data.currencyCode) : NOT_AVAILABLE}</p>
            {m.yardstick && <YardstickLine yardstick={m.yardstick} />}
            <p><TrustBadge status={detail.data?.meta.dataStatus} /></p>
            {selection?.propertyId && <div className="work-actions"><AskFigureButton anchor={{ propertyId: selection.propertyId, anchorKind: 'METRIC', anchorCode: data.definition.code, label: data.definition.name }} /></div>}
          </Card>
        )}
        {gauge && <Picture id="kpi-gauge" data={gauge} />}
        {data.note && <Card info><p>{data.note}</p></Card>}
        {chart && <Card><ChartWidget chart={chart} asOfUtc={detail.data?.meta.asOfUtc} /></Card>}
            </>
          ) },
          ...(data.properties.length > 0 ? [{ id: 'properties', title: 'By property, worst first', icon: 'properties' as const, bare: true, badge: { count: data.properties.length, noun: 'properties' }, node: <><KpiSkyline data={data} asOfUtc={detail.data?.meta.asOfUtc} /><Properties data={data} filters={filters ?? {}} /></> }] : []),
          { id: 'meaning', title: 'What it means', icon: 'meaning', bare: true, node: (
        <Card labelledBy="kpi-about">
          <h3 id="kpi-about">What it means</h3>
          <p>{data.definition.definition}</p>
          <p className="muted">Formula: {data.definition.formula}</p>
          <p className="muted">{data.definition.code}, definition {data.definition.version}. Owner: {ownerName(data.definition.ownerRoleCode)}.</p>
        </Card>
          ) },
          ...(user?.permissions.includes('ACTIONS.WRITE') ? [{ id: 'work', title: 'Exceptions and actions', icon: 'work' as const, bare: true, node: <Work code={data.definition.code} name={data.definition.name} /> }] : []),
        ]} />
        {selection?.propertyId && <NotesPanel anchor={{ propertyId: selection.propertyId }} heading="Notes on this property" />}
      </div>
    </>
  )
}

const money = (value: number, unit: string, currency?: string) =>
  unit === 'CURRENCY' && currency ? new Intl.NumberFormat('en-US', { style: 'currency', currency, maximumFractionDigits: 0 }).format(value) : formatValue(value, unit)

function Properties({ data, filters }: { data: KpiDetailData; filters: Record<string, string> }) {
  const { unit } = data.definition
  return (
    <Card>
      <ManagedTable
        tableId="kpi-properties"
        exportSpec={{ page: 'kpi', widget: data.definition.code.toLowerCase(), filters }}
        title="By property, worst first"
        headingLevel={3}
        columns={[
          { key: 'name', label: 'Property', dataType: 'TEXT' },
          { key: 'value', label: 'Value', dataType: unit === 'CURRENCY' || unit === 'PERCENT' || unit === 'RATIO' ? unit : 'NUMBER' },
          { key: 'standing', label: 'Standing', dataType: 'STATUS' },
        ]}
        rows={data.properties.map((p) => ({ id: p.propertyId, name: p.propertyName, route: p.route, value: p.value ?? null, standing: p.yardstick.text }))}
        rowKey={(r) => String(r.id)}
        renderCell={(c, r) => {
          const p = data.properties.find((x) => x.propertyId === r.id)
          if (!p) return undefined
          if (c.key === 'value') return isNumber(p.value) ? money(p.value, unit, data.currencyCode) : NOT_AVAILABLE
          if (c.key === 'standing') return yardstickBadge(p.yardstick) ? <YardstickLine yardstick={p.yardstick} /> : <span className="muted">{p.yardstick.text}</span>
          return undefined
        }}
      />
    </Card>
  )
}

function Work({ code, name }: { code: string; name: string }) {
  const { owner, selection } = useWorkspace()
  const params: Record<string, string> = selection?.propertyId ? { propertyId: selection.propertyId } : {}
  const exceptions = useQuery({ queryKey: queryKeys.work(owner, 'exceptions', params), queryFn: ({ signal }) => listExceptions({ ...params, pageSize: 100 }, signal) })
  const actions = useQuery({ queryKey: queryKeys.work(owner, 'actions', { ...params, assignedToMe: 'false' }), queryFn: ({ signal }) => listActions({ ...params, assignedToMe: false, pageSize: 100 }, signal) })
  const related = relatedWork(code, exceptions.data?.data.items ?? [], actions.data?.data.items ?? [])
  const failed = exceptions.isError || actions.isError
  return (
    <Card labelledBy="kpi-work">
      <h3 id="kpi-work">Exceptions and actions</h3>
      {failed && <p role="alert">The exceptions and actions could not be loaded.</p>}
      {!failed && related.exceptions.length === 0 && <p className="muted">No exception has been raised on this measure in this scope.</p>}
      {related.exceptions.length > 0 && (
        <ul>{related.exceptions.map((e) => <li key={e.exceptionId}><Link to={`/work/exceptions/${e.exceptionId}`}>{e.title}</Link>{e.propertyName && <span className="muted"> {e.propertyName}</span>}</li>)}</ul>
      )}
      {related.actions.length > 0 && (
        <>
          <h3>Actions on them</h3>
          <ul>{related.actions.map((a) => <li key={a.actionId}><Link to={`/work/actions/${a.actionId}`}>{a.title}</Link> <span className="muted">{a.statusCode.replaceAll('_', ' ').toLowerCase()}</span></li>)}</ul>
        </>
      )}
      <p><Link className="chip" to="/work" state={{ draftAction: `Improve ${name}`.slice(0, 200) }}><ListChecks aria-hidden="true" /> Create action</Link></p>
    </Card>
  )
}
