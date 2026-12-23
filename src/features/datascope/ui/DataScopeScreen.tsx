import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'
import { getDataScopeDatasets, queryDataScope } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DataScopeLimits, DataScopeResult } from '../../../shared/api/types'
import { useWide } from '../../../shared/hooks/useWide'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { SelectField } from '../../../shared/ui/Field'
import { ChartColumn, Check, Compass, Grid3x3, RotateCcw, SlidersHorizontal } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { describeAnalysis, toChart } from '../logic/result'
import { readAnalysis, toSpec, writeAnalysis, type Analysis, type ViewKind } from '../logic/spec'
import type { Dataset } from '../logic/types'
import { FilterDialog } from './FilterDialog'
import { Pivot } from './Pivot'
import { Shelf } from './Shelf'
import '../../../styles/datascope.css'

/** DataScope (docs/datascope-plan.md, DS1): arrange a dataset the person's permissions allow and read the answer. The server computes every figure. */
export default function DataScopeScreen() {
  const { owner } = useWorkspace()
  const catalogue = useQuery({ queryKey: queryKeys.team(owner, 'datascope-datasets'), queryFn: ({ signal }) => getDataScopeDatasets(signal) })
  const [params] = useSearchParams()
  const data = catalogue.data?.data
  const d = data?.datasets.find((x) => x.code === params.get('d')) ?? data?.datasets[0]
  return (
    <>
      <PageHeader title="DataScope" subtext={d ? `${d.label}: rearrange it and dig in` : 'Rearrange the data and dig in'} icon={Compass} back />
      <div className="page ds-page">
        {catalogue.isPending && <Skeleton height="12rem" />}
        {catalogue.isError && <Banner kind="danger" title="DataScope could not be opened"><p>{saveProblem(catalogue.error)}</p></Banner>}
        {data && !d && <Card><p>Your role has no dataset to explore yet.</p></Card>}
        {data && d && <Workbench d={d} datasets={data.datasets} limits={data.limits} />}
      </div>
    </>
  )
}

function Workbench({ d, datasets, limits }: { d: Dataset; datasets: Dataset[]; limits: DataScopeLimits }) {
  const { owner } = useWorkspace()
  const wide = useWide()
  const [params, setParams] = useSearchParams()
  const a = readAnalysis(params, d, limits)
  const change = (next: Analysis, replace = false) => setParams(writeAnalysis(next), { replace })
  const spec = toSpec(a)
  const key = JSON.stringify(spec)
  // The previous answer stays on screen while the next one is fetched.
  const query = useQuery({ queryKey: queryKeys.team(owner, 'datascope', key), queryFn: ({ signal }) => queryDataScope(spec, signal), placeholderData: keepPreviousData })
  const result = query.data?.data
  const [sheet, setSheet] = useState(false)
  const [filtering, setFiltering] = useState<string | null>(null)
  const shelf = <Shelf d={d} a={a} limits={limits} period={result ? { from: result.fromDate, to: result.toDate } : undefined} change={change} onFilter={(code) => { setSheet(false); setFiltering(code) }} />

  return (
    <div className="ds">
      {wide && <aside className="ds__shelf" aria-label="Fields and figures">{shelf}</aside>}
      <div className="ds__main">
        <Card labelledBy="ds-q">
          {datasets.length > 1 && <SelectField label="Dataset" value={d.code} options={datasets.map((x) => ({ value: x.code, label: x.label }))} onChange={(code) => setParams({ d: code })} />}
          <h2 id="ds-q">{describeAnalysis(d, a.rows, a.columns, a.measures)}</h2>
          <p className="muted" role="status">
            {query.isFetching ? 'Working it out.' : result ? `${formatDate(result.fromDate)} to ${formatDate(result.toDate)}, as of ${formatDate(result.asOfDate)}. ${result.propertiesInScope} ${result.propertiesInScope === 1 ? 'property' : 'properties'} in your access. Illustrative data.` : ''}
          </p>
          <div className="work-actions">
            {!wide && <Button icon={SlidersHorizontal} onClick={() => setSheet(true)}>Change view</Button>}
            {([['table', 'Table', Grid3x3], ['chart', 'Chart', ChartColumn]] as const).map(([view, label, Icon]) => (
              <button key={view} type="button" className="chip" aria-pressed={a.view === view} onClick={() => change({ ...a, view: view as ViewKind }, true)}>
                <Icon aria-hidden="true" focusable="false" className="btn__icon" />{label}
              </button>
            ))}
            <Button icon={RotateCcw} variant="secondary" disabled={[...params.keys()].length === 0} onClick={() => setParams({})}>Start over</Button>
          </div>
        </Card>
        {query.isError && <Banner kind="danger" title="The analysis could not be run"><p>{saveProblem(query.error)}</p></Banner>}
        {query.isPending && <Skeleton height="16rem" />}
        {result && !query.isError && (
          <div className="ds-result" aria-busy={query.isFetching}>
            <Card>
              {result.rows.length === 0 && result.grandTotal.every((c) => !c.value) ? <p>Nothing matches. Widen the period or clear a filter.</p>
                : a.view === 'chart' ? <ResultChart d={d} result={result} />
                  : <Pivot key={result.rowFields.join()} d={d} a={a} limits={limits} result={result} change={change} startClosed={!wide} />}
            </Card>
          </div>
        )}
      </div>
      {sheet && !wide && (
        <Dialog title="Change view" subtext="Rows, columns, figures, filters and period." icon={SlidersHorizontal} onClose={() => setSheet(false)}>
          {shelf}
          <div className="work-actions"><Button icon={Check} onClick={() => setSheet(false)}>Show the answer</Button></div>
        </Dialog>
      )}
      {filtering && <FilterDialog d={d} a={a} dimension={filtering} apply={(next) => { setFiltering(null); change(next) }} onClose={() => setFiltering(null)} />}
    </div>
  )
}

function ResultChart({ d, result }: { d: Dataset; result: DataScopeResult }) {
  const [measure, setMeasure] = useState('')
  const index = Math.max(0, result.measures.findIndex((m) => m.code === measure))
  const chart = toChart(result, d, index)
  return (
    <>
      {result.measures.length > 1 && <SelectField label="Figure in the chart" value={result.measures[index]!.code} options={result.measures.map((m) => ({ value: m.code, label: m.label }))} onChange={setMeasure} />}
      {chart ? <ChartWidget chart={chart} chartId="datascope" headingLevel={3} /> : <p>There is nothing to chart. Add a field to rows or columns.</p>}
      {result.rowFields.length > 1 && <p className="muted">The chart shows the first row field. Step into a row in the table to chart what is under it.</p>}
    </>
  )
}
