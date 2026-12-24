import { useMemo, useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'
import { getTeamDataScopeDatasets, queryTeamDataScope, type TeamDataScopeApp } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DataScopeLimits } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'
import { useWide } from '../../../shared/hooks/useWide'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { SelectField } from '../../../shared/ui/Field'
import { ChartColumn, Check, CircleHelp, Grid3x3, RotateCcw, SlidersHorizontal, Telescope } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { quietWorkspace } from '../../../shared/workspace/quietWorkspace'
import { WorkspaceContext } from '../../../shared/workspace/useWorkspace'
import { describeAnalysis } from '../logic/result'
import { COMPARE_LABELS, compareChoices, LENS_LABELS, lensChoices, readAnalysis, setShown, shownValue, toSpec, writeAnalysis, type Analysis, type ViewKind } from '../logic/spec'
import { TEAM_STARTERS, teamStarterAnalysis } from '../logic/teamStarters'
import type { Dataset } from '../logic/types'
import { FilterDialog } from './FilterDialog'
import { FreshnessLine } from './FreshnessLine'
import { Pivot } from './Pivot'
import { ResultChart } from './ResultChart'
import { Shelf } from './Shelf'
import '../../../styles/datascope.css'

/** DataScope for a team app (DS10) or an outside company's or partner's (DS11): arrange their own datasets and read the answer. Nothing is saved, sent or drilled into. */
function TeamDataScope({ app }: { app: TeamDataScopeApp }) {
  const userId = useSession()?.user.userId ?? ''
  const workspace = useMemo(() => quietWorkspace(userId), [userId])
  const catalogue = useQuery({ queryKey: queryKeys.team(workspace.owner, 'datascope-team', app), queryFn: ({ signal }) => getTeamDataScopeDatasets(app, signal) })
  const [params] = useSearchParams()
  const data = catalogue.data?.data
  const d = data?.datasets.find((x) => x.code === params.get('d')) ?? data?.datasets[0]
  return (
    <WorkspaceContext.Provider value={workspace}>
      <PageHeader title="Explore" subtext={d ? d.description : 'Rearrange your own data and dig in'} icon={Telescope} back />
      <div className="page ds-page">
        {catalogue.isPending && <Skeleton height="12rem" />}
        {catalogue.isError && <Banner kind="danger" title="Explore could not be opened"><p>{saveProblem(catalogue.error)}</p></Banner>}
        {data && !d && <Card><p>Your role has no dataset to explore.</p></Card>}
        {data && d && <Workbench app={app} d={d} datasets={data.datasets} limits={data.limits} />}
      </div>
    </WorkspaceContext.Provider>
  )
}

function Workbench({ app, d, datasets, limits }: { app: TeamDataScopeApp; d: Dataset; datasets: Dataset[]; limits: DataScopeLimits }) {
  const owner = { userId: useSession()?.user.userId ?? '', persona: null }
  const wide = useWide()
  const [params, setParams] = useSearchParams()
  const a = readAnalysis(params, d, limits)
  const change = (next: Analysis, replace = false) => setParams(writeAnalysis(next), { replace })
  const spec = toSpec(a)
  // The previous answer stays on screen while the next one is fetched.
  const query = useQuery({ queryKey: queryKeys.team(owner, 'datascope', app, JSON.stringify(spec)), queryFn: ({ signal }) => queryTeamDataScope(app, spec, signal), placeholderData: keepPreviousData })
  const result = query.data?.data
  const [sheet, setSheet] = useState(false)
  const [filtering, setFiltering] = useState<string | null>(null)
  const shown = [
    ...compareChoices(d, a).map((c) => ({ value: `cmp:${c}`, label: `Against ${COMPARE_LABELS[c]?.toLowerCase()}` })),
    ...lensChoices(d, a).map((l) => ({ value: `lens:${l}`, label: LENS_LABELS[l] ?? l })),
  ]
  const starters = TEAM_STARTERS.flatMap((s) => { const made = teamStarterAnalysis(s, datasets); return made ? [{ ...s, made }] : [] })
  const shelf = <Shelf d={d} a={a} limits={limits} period={result ? { from: result.fromDate, to: result.toDate } : undefined} change={change} onFilter={(code) => { setSheet(false); setFiltering(code) }} />

  return (
    <div className="ds">
      {wide && <aside className="ds__shelf" aria-label="Fields and figures">{shelf}</aside>}
      <div className="ds__main">
        <Card labelledBy="ds-q">
          {datasets.length > 1 && <SelectField label="Dataset" value={d.code} options={datasets.map((x) => ({ value: x.code, label: x.label }))}
            onChange={(code) => setParams({ d: code })} />}
          {d.minimumGroup && <p className="muted">A group of fewer than {d.minimumGroup} is hidden, and others with it so it cannot be worked out from a total.</p>}
          <h2 id="ds-q">{describeAnalysis(d, a.rows, a.columns, a.measures)}</h2>
          <p className="muted" role="status">
            {query.isFetching ? 'Working it out.' : result ? `${formatDate(result.fromDate)} to ${formatDate(result.toDate)}, as of ${formatDate(result.asOfDate)}. ${app === 'crew' ? 'Your company only. ' : app === 'connect' ? 'Your agreements only. ' : `${result.propertiesInScope} of your ${result.propertiesInScope === 1 ? 'property' : 'properties'}. `}Illustrative data.` : ''}
          </p>
          {result?.compareNote && <p className="muted">{result.compareNote}</p>}
          <FreshnessLine freshness={result?.freshness} />
          {shown.length > 0 && <SelectField label="Set against or show as" value={shownValue(a)} emptyLabel="Plain figures" options={shown} onChange={(v) => change(setShown(a, v))} />}
          <div className="work-actions">
            {!wide && <Button icon={SlidersHorizontal} onClick={() => setSheet(true)}>Change view</Button>}
            {([['table', 'Table', Grid3x3], ['chart', 'Chart', ChartColumn]] as const).map(([view, label, Icon]) => (
              <button key={view} type="button" className="chip" aria-pressed={a.view === view} onClick={() => change({ ...a, view: view as ViewKind }, true)}>
                <Icon aria-hidden="true" focusable="false" className="btn__icon" />{label}
              </button>
            ))}
            <Button icon={RotateCcw} variant="secondary" disabled={[...params.keys()].length === 0} onClick={() => setParams({})}>Start over</Button>
          </div>
          {starters.length > 0 && (
            <div className="work-actions" role="group" aria-label="Ready questions">
              {starters.map((s) => <Button key={s.id} icon={CircleHelp} variant="secondary" onClick={() => change(s.made)}>{s.question}</Button>)}
            </div>
          )}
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
      {filtering && <FilterDialog d={d} a={a} dimension={filtering} run={(next, signal) => queryTeamDataScope(app, next, signal)} apply={(next) => { setFiltering(null); change(next) }} onClose={() => setFiltering(null)} />}
    </div>
  )
}

export function LeasingExplore() {
  return <TeamDataScope app="leasing" />
}

export function LivingExplore() {
  return <TeamDataScope app="living" />
}

export function CrewExplore() {
  return <TeamDataScope app="crew" />
}

export function ConnectExplore() {
  return <TeamDataScope app="connect" />
}
