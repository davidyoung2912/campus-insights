import { lazy, Suspense, useEffect, useRef, useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useNavigate, useSearchParams } from 'react-router'
import { getDataScopeDatasets, queryDataScope, tieOutDataScope } from '../../../shared/api/dataScopeEndpoints'
import { useReportReading } from '../../../shared/tools/useReportReading'
import { arrangementText, methodText, pivotText, smallGroupText, tieOutText } from '../logic/readings'
import { queryKeys, type KeyOwner } from '../../../shared/api/queryKeys'
import type { DataScopeAnalysisSpec, DataScopeLimits } from '../../../shared/api/types'
import { useWide } from '../../../shared/hooks/useWide'
import { getDataScopeAnalysis } from '../../../shared/api/dataScopeEndpoints'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { SelectField } from '../../../shared/ui/Field'
import { ChartColumn, Check, CircleHelp, Telescope, Download, Eye, FolderOpen, Grid3x3, History, Lightbulb, ListPlus, Presentation, RotateCcw, Save, ShieldCheck, SlidersHorizontal, X } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { PresentationMode } from '../../../shared/widgets/ui/PresentationMode'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { METHOD_LABELS, methodsFor, WHAT_IF_PERMISSIONS, type MethodCode } from '../logic/method'
import { fromSpec } from '../logic/ask'
import { followUp, watchable } from '../logic/followUp'
import { describeAnalysis, rememberNames } from '../logic/result'
import { carry, COMPARE_LABELS, compareChoices, LENS_LABELS, lensChoices, readAnalysis, setShown, shownValue, toSpec, writeAnalysis, type Analysis, type ViewKind } from '../logic/spec'
import { currentStep, emptyTrail, stepLabel, visit, type Step, type Trail } from '../logic/trail'
import type { Dataset } from '../logic/types'
import { ActionDialog } from './ActionDialog'
import { AskBar } from './AskBar'
import { WhereToLook } from './WhereToLook'
import { WinstonSummary } from './WinstonSummary'
import { FilterDialog } from './FilterDialog'
import { ExplainPanel } from './ExplainPanel'
import { FreshnessLine } from './FreshnessLine'
import { Pivot, type PickedCell } from './Pivot'
import { RecordsCard } from './RecordsCard'
import { TrailPanel } from './TrailPanel'
import { XrayPanel } from './XrayPanel'
import { SetPicker } from './SetPicker'
import { Shelf } from './Shelf'
import { StarterDialog } from './StarterDialog'
import { TimeMachine } from './TimeMachine'
import { WatchDialog } from './WatchDialog'
import { canUpdate, keptAddress } from '../logic/saved'
import { ExportDialog } from './ExportDialog'
import { ResultChart } from './ResultChart'
import { SaveDialog } from './SaveDialog'
import { SavedCard } from './SavedCard'
import { SavedDialog } from './SavedDialog'
import { StoryDialog } from './StoryDialog'
import { StorySlide } from './StorySlide'
import { UpdateSavedDialog } from './UpdateSavedDialog'
import '../../../styles/datascope.css'

const MethodView = lazy(() => import('./MethodView'))

/** The trail of each signed-in person, kept while the app is open. Codes and keys only. */
const trails = new Map<KeyOwner, Trail>()

/** DataScope (docs/datascope-plan.md, DS1 and DS2): arrange a dataset the person's permissions allow and read the answer. The server computes every figure. */
export default function DataScopeScreen() {
  const { owner } = useWorkspace()
  const catalogue = useQuery({ queryKey: queryKeys.team(owner, 'datascope-datasets'), queryFn: ({ signal }) => getDataScopeDatasets(signal) })
  const [params] = useSearchParams()
  const data = catalogue.data?.data
  const d = data?.datasets.find((x) => x.code === params.get('d')) ?? data?.datasets[0]
  return (
    <>
      <PageHeader title="DataScope" subtext={d ? `${d.label}: rearrange it and dig in` : 'Rearrange the data and dig in'} icon={Telescope} back />
      <div className="page ds-page">
        {catalogue.isPending && <Skeleton height="12rem" />}
        {catalogue.isError && <Banner kind="danger" title="DataScope could not be opened"><p>{saveProblem(catalogue.error)}</p></Banner>}
        {data && !d && <Card><p>Your role has no dataset to explore yet.</p></Card>}
        {data && d && <Workbench d={d} datasets={data.datasets} limits={data.limits} registryVersion={data.registryVersion} today={catalogue.data?.meta?.asOfUtc?.slice(0, 10)} />}
      </div>
    </>
  )
}

type Open = { kind: 'explain' } | { kind: 'starters' } | { kind: 'trail' } | { kind: 'xray'; picked: PickedCell }
  | { kind: 'save' } | { kind: 'update' } | { kind: 'saved' } | { kind: 'story' } | { kind: 'export' } | { kind: 'present' }
  | { kind: 'action' } | { kind: 'watch' }

function Workbench({ d, datasets, limits, registryVersion, today }: { d: Dataset; datasets: Dataset[]; limits: DataScopeLimits; registryVersion: string; today?: string }) {
  const { owner, user } = useWorkspace()
  const wide = useWide()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const a = readAnalysis(params, d, limits)
  const toWatch = a.method ? [] : watchable(d, a)
  const may = (permission: string) => user?.permissions.includes(permission) === true
  const change = (next: Analysis, replace = false) => setParams(writeAnalysis(next), { replace })
  // What was just saved, or opened from a saved link. Changing the analysis leaves it behind, but it is remembered so that it can be updated.
  const savedId = params.get('saved')
  const [openedId, setOpenedId] = useState(savedId)
  // Taken up only when the address changes: the address can lag a render behind Start over, which must not bring the old one back.
  const [seenId, setSeenId] = useState(savedId)
  if (savedId !== seenId) {
    setSeenId(savedId)
    if (savedId) setOpenedId(savedId)
  }
  const openedQuery = useQuery({ queryKey: queryKeys.team(owner, 'datascope-opened', openedId ?? ''), queryFn: ({ signal }) => getDataScopeAnalysis(openedId!, signal), retry: false, enabled: openedId !== null })
  // One that has since been removed is not offered for updating.
  const opened = openedQuery.isError ? undefined : openedQuery.data?.data
  const showSaved = (id: string) => setParams((was) => { const next = new URLSearchParams(was.size > 0 ? was : writeAnalysis(a)); next.set('saved', id); return next }, { replace: true })
  const forget = () => { setOpenedId(null); setParams((was) => { const next = new URLSearchParams(was); next.delete('saved'); return next }, { replace: true }) }
  const spec = toSpec(a)
  const key = JSON.stringify(spec)
  // The previous answer stays on screen while the next one is fetched.
  const query = useQuery({ queryKey: queryKeys.team(owner, 'datascope', key), queryFn: ({ signal }) => queryDataScope(spec, signal), placeholderData: keepPreviousData, enabled: !a.method })
  const result = a.method ? undefined : query.data?.data
  const [sheet, setSheet] = useState(false)
  const [filtering, setFiltering] = useState<string | null>(null)
  const [open, setOpen] = useState<Open | null>(null)
  // The records asked for belong to the analysis they were asked from.
  const [records, setRecords] = useState<{ key: string; picked: PickedCell } | null>(null)
  const [besideStep, setBesideStep] = useState<number | null>(null)
  const [carried, setCarried] = useState('')
  // Member names met so far: a filter in the address is an id, and is said by name.
  const [names] = useState(() => new Map<string, string>())
  if (result) rememberNames(names, result)

  const [trail, setTrail] = useState<Trail>(() => trails.get(owner) ?? emptyTrail)
  // Moving the as-of date is looking, not a new step.
  const address = writeAnalysis({ ...a, asOf: undefined }).toString()
  if (currentStep(trail)?.address !== address) {
    setTrail(visit(trail, address, (from) => {
      const fromParams = from && new URLSearchParams(from.address)
      const fromSet = datasets.find((x) => x.code === fromParams?.get('d'))
      return stepLabel(d, fromParams && fromSet ? readAnalysis(fromParams, fromSet, limits) : undefined, a, names)
    }))
  }
  useEffect(() => { trails.set(owner, trail) }, [owner, trail])

  const tieQuery = useQuery({ queryKey: queryKeys.team(owner, 'datascope-tie', key), queryFn: ({ signal }) => tieOutDataScope(spec, signal), retry: false, placeholderData: keepPreviousData, enabled: !a.method })
  // A badge from the last answer is never shown against this one.
  const tie = a.method || tieQuery.isPlaceholderData ? undefined : tieQuery.data?.data
  // What the page tools read: only the pivot's answer, and only when it is the one on screen.
  const read = result && !query.isError && !query.isPlaceholderData ? result : undefined
  useReportReading('ds-method', read && methodText(d, read))
  useReportReading('ds-arrangement', read && arrangementText(d, a, read, names))
  useReportReading('ds-tie-out', read && tie && tieOutText(d, read, tie))
  useReportReading('ds-small-groups', read && smallGroupText(d, read))
  useReportReading('ds-pivot', read && pivotText(read))
  const overTime = a.method === 'TREND' || a.method === 'PACE' || (!a.method && d.snapshot)

  const besideAddress = trail.steps.find((s) => s.id === besideStep)
  const shown = [
    ...compareChoices(d, a).map((c) => ({ value: `cmp:${c}`, label: `Against ${COMPARE_LABELS[c]?.toLowerCase()}` })),
    ...lensChoices(d, a).map((l) => ({ value: `lens:${l}`, label: LENS_LABELS[l] ?? l })),
  ]
  const pick = (code: string) => {
    const next = datasets.find((x) => x.code === code)
    if (!next) return
    const moved = carry(a, next)
    setCarried(moved.carried.length > 0 ? `Kept the ${moved.carried.map((c) => next.dimensions.find((x) => x.code === c)?.label.toLowerCase() ?? c).join(' and ')} filter.` : '')
    setOpen(null)
    change(moved.analysis)
  }
  const applySpec = (next: DataScopeAnalysisSpec) => {
    const analysis = fromSpec(next, datasets, limits)
    if (!analysis) return
    setCarried('')
    setOpen(null)
    change(analysis)
  }
  // Closing something drawn under the answer takes its button with it, so focus goes back to the answer's heading.
  const backToAnswer = () => document.getElementById('ds-q')?.focus()
  const shelf = <Shelf key={d.code} d={d} a={a} limits={limits} asOf={a.asOf ?? today ?? result?.asOfDate} period={result ? { from: result.fromDate, to: result.toDate } : undefined} change={change} onFilter={(code) => { setSheet(false); setFiltering(code) }} />

  return (
    <div className="ds">
      {wide && <aside className="ds__shelf" aria-label="Fields and figures">{shelf}</aside>}
      <div className="ds__main">
        <AskBar current={spec} apply={applySpec} />
        {savedId && <SavedCard key={savedId} id={savedId} datasets={datasets} limits={limits} removed={forget} restored={(to) => { setCarried(''); setParams(to) }} />}
        <Card labelledBy="ds-q">
          {datasets.length > 1 && <SelectField label="Dataset" value={d.code} options={datasets.map((x) => ({ value: x.code, label: x.label }))} onChange={pick} />}
          {carried && <p className="muted" role="status">{carried}</p>}
          <SetPicker a={a} change={change} />
          {d.minimumGroup && <p className="muted">A group of fewer than {d.minimumGroup} is hidden, and others with it so it cannot be worked out from a total.</p>}
          <h2 id="ds-q" tabIndex={-1}>{a.method ? `${d.label}: ${METHOD_LABELS[a.method].toLowerCase()}` : describeAnalysis(d, a.rows, a.columns, a.measures)}</h2>
          <SelectField label="Method" value={a.method ?? ''} emptyLabel="Pivot: rows and columns" options={methodsFor(d).filter((m) => m !== 'WHATIF' || WHAT_IF_PERMISSIONS.every(may)).map((m) => ({ value: m, label: METHOD_LABELS[m] }))}
            onChange={(m) => change({ ...a, method: (m || undefined) as MethodCode | undefined, of: undefined, field: undefined, by: undefined, peers: undefined, against: undefined, lens: undefined })} />
          {a.method && <p className="muted">A method reads the filters and the period. Rows and columns belong to the pivot.</p>}
          {overTime && today && <TimeMachine today={today} value={a.asOf} busy={query.isFetching} onChange={(asOf) => change({ ...a, asOf, from: undefined, to: undefined }, true)} />}
          <p className="muted" role="status">
            {query.isFetching ? 'Working it out.' : result ? `${formatDate(result.fromDate)} to ${formatDate(result.toDate)}, as of ${formatDate(result.asOfDate)}. ${result.propertiesInScope} ${result.propertiesInScope === 1 ? 'property' : 'properties'} in your access. Illustrative data.` : ''}
          </p>
          {result?.compareNote && <p className="muted">{result.compareNote}</p>}
          <FreshnessLine freshness={result?.freshness} />
          {tie && tie.status !== 'NOT_COMPARABLE' && (
            <p className={tie.status === 'MATCH' ? 'badge badge--good' : 'badge badge--warn'} role="status">
              <ShieldCheck aria-hidden="true" focusable="false" className="btn__icon" />{tie.status === 'MATCH' ? `Ties out with ${tie.source}` : `Differs from ${tie.source}: open a figure to see`}
            </p>
          )}
          {!a.method && <SelectField label="Set against or show as" value={shownValue(a)} emptyLabel="Plain figures" options={shown} onChange={(v) => change(setShown(a, v))} />}
          <div className="work-actions">
            <Button icon={Lightbulb} onClick={() => setOpen({ kind: 'explain' })}>Explain this number</Button>
            <Button icon={CircleHelp} variant="secondary" onClick={() => setOpen({ kind: 'starters' })}>Questions</Button>
            <Button icon={History} variant="secondary" onClick={() => setOpen({ kind: 'trail' })}>Trail ({trail.steps.length})</Button>
            <Button icon={Save} variant="secondary" onClick={() => setOpen({ kind: 'save' })}>Save</Button>
            {opened && canUpdate(opened, address) && <Button icon={Save} variant="secondary" onClick={() => setOpen({ kind: 'update' })}>Update saved</Button>}
            <Button icon={FolderOpen} variant="secondary" onClick={() => setOpen({ kind: 'saved' })}>Saved</Button>
            <Button icon={Presentation} variant="secondary" onClick={() => setOpen({ kind: 'present' })}>Present</Button>
            {may('ACTIONS.WRITE') && <Button icon={ListPlus} variant="secondary" onClick={() => setOpen({ kind: 'action' })}>Create action</Button>}
            {may('AUTOMATION.MANAGE') && toWatch.length > 0 && <Button icon={Eye} variant="secondary" onClick={() => setOpen({ kind: 'watch' })}>Watch this</Button>}
            {!a.method && <Button icon={Download} variant="secondary" onClick={() => setOpen({ kind: 'export' })}>Export</Button>}
            {!wide && <Button icon={SlidersHorizontal} onClick={() => setSheet(true)}>Change view</Button>}
            {!a.method && ([['table', 'Table', Grid3x3], ['chart', 'Chart', ChartColumn]] as const).map(([view, label, Icon]) => (
              <button key={view} type="button" className="chip" aria-pressed={a.view === view} onClick={() => change({ ...a, view: view as ViewKind }, true)}>
                <Icon aria-hidden="true" focusable="false" className="btn__icon" />{label}
              </button>
            ))}
            <Button icon={RotateCcw} variant="secondary" disabled={[...params.keys()].length === 0} onClick={() => { setOpenedId(null); setParams({}) }}>Start over</Button>
          </div>
        </Card>
        {!a.method && query.isError && <Banner kind="danger" title="The analysis could not be run"><p>{saveProblem(query.error)}</p></Banner>}
        {a.method && <Suspense fallback={<Skeleton height="16rem" />}><MethodView d={d} a={a} method={a.method} change={change} /></Suspense>}
        {!a.method && query.isPending && <Skeleton height="16rem" />}
        {result && !query.isError && (
          <div className="ds-result" aria-busy={query.isFetching}>
            <Card>
              {result.rows.length === 0 && result.grandTotal.every((c) => !c.value) ? <p>Nothing matches. Widen the period or clear a filter.</p>
                : a.view === 'chart' ? <ResultChart d={d} result={result} />
                  : <Pivot key={result.rowFields.join()} d={d} a={a} limits={limits} result={result} change={change} startClosed={!wide} onCell={(picked) => setOpen({ kind: 'xray', picked })} />}
            </Card>
          </div>
        )}
        {result && !query.isError && !query.isPlaceholderData && <WinstonSummary spec={spec} />}
        {result && !query.isError && <WhereToLook spec={spec} open={applySpec} />}
        {result && records?.key === key && result.measures[records.picked.measure] && <RecordsCard spec={spec} measure={result.measures[records.picked.measure]!} picked={records.picked} onClose={() => { setRecords(null); backToAnswer() }} />}
        {besideAddress && <Beside step={besideAddress} datasets={datasets} limits={limits} names={names} change={change} go={(to) => { setBesideStep(null); setParams(to) }} onClose={() => { setBesideStep(null); backToAnswer() }} />}
      </div>
      {open?.kind === 'explain' && <ExplainPanel key={`${a.dataset}:${a.measures[0]}:${a.compare ?? ''}`} d={d} a={a} limits={limits} change={change} onClose={() => setOpen(null)} />}
      {open?.kind === 'starters' && <StarterDialog datasets={datasets} onClose={() => setOpen(null)} open={(starter, to) => { setCarried(''); setOpenedId(null); setParams(to); setOpen(starter.explain ? { kind: 'explain' } : null) }} />}
      {open?.kind === 'trail' && <TrailPanel trail={trail} go={(to) => setParams(to)} beside={(step) => { setBesideStep(step); setOpen(null) }} story={() => setOpen({ kind: 'story' })} onClose={() => setOpen(null)} />}
      {open?.kind === 'save' && <SaveDialog address={keptAddress(address)} suggested={describeAnalysis(d, a.rows, a.columns, a.measures)} saved={showSaved} onClose={() => setOpen(null)} />}
      {open?.kind === 'update' && opened && <UpdateSavedDialog existing={opened} address={address} updated={() => showSaved(opened.analysisId)} onClose={() => setOpen(null)} />}
      {open?.kind === 'saved' && <SavedDialog onClose={() => setOpen(null)} open={(to) => { setCarried(''); setOpen(null); setParams(to) }} />}
      {open?.kind === 'story' && <StoryDialog trail={trail} saved={showSaved} onClose={() => setOpen(null)} />}
      {open?.kind === 'export' && <ExportDialog spec={spec} onClose={() => setOpen(null)} />}
      {open?.kind === 'present' && <PresentationMode onClose={() => setOpen(null)} slides={[{ key: address, title: a.method ? `${d.label}: ${METHOD_LABELS[a.method].toLowerCase()}` : describeAnalysis(d, a.rows, a.columns, a.measures), node: <StorySlide address={address} datasets={datasets} limits={limits} /> }]} />}
      {open?.kind === 'action' && (() => {
        const draft = followUp(d, a, names, result ? `${formatDate(result.fromDate)} to ${formatDate(result.toDate)}` : undefined)
        return <ActionDialog draft={draft} analysisAddress={keptAddress(address)}
          onClose={() => setOpen(null)} onCreated={(made) => { setOpen(null); void navigate(`/work/actions/${made.actionId}`) }} />
      })()}
      {open?.kind === 'watch' && <WatchDialog a={a} measures={toWatch} address={keptAddress(address)} onClose={() => setOpen(null)} />}
      {open?.kind === 'xray' && result && <XrayPanel d={d} a={a} result={result} picked={open.picked} names={names} registryVersion={registryVersion} tie={tie} onRecords={() => { setRecords({ key, picked: open.picked }); setOpen(null) }} onClose={() => setOpen(null)} />}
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

/** An earlier step under the answer, to read one against the other. */
function Beside({ step, datasets, limits, names, change, go, onClose }: {
  step: Step; datasets: Dataset[]; limits: DataScopeLimits; names: Map<string, string>; change: (next: Analysis) => void; go: (address: string) => void; onClose: () => void
}) {
  const { owner } = useWorkspace()
  const wide = useWide()
  const params = new URLSearchParams(step.address)
  const d = datasets.find((x) => x.code === params.get('d')) ?? datasets[0]!
  const a = readAnalysis(params, d, limits)
  const spec = toSpec(a)
  const query = useQuery({ queryKey: queryKeys.team(owner, 'datascope', JSON.stringify(spec)), queryFn: ({ signal }) => queryDataScope(spec, signal) })
  const result = query.data?.data
  if (result) rememberNames(names, result)
  const heading = useRef<HTMLHeadingElement>(null)
  // It opens below the answer after the Trail closes, so it is brought to the person.
  useEffect(() => { heading.current?.focus() }, [step.id])
  return (
    <Card labelledBy="ds-beside">
      <h2 id="ds-beside" ref={heading} tabIndex={-1}>Side by side: {step.label}</h2>
      <p className="muted">{describeAnalysis(d, a.rows, a.columns, a.measures)}</p>
      <div className="work-actions">
        <Button icon={History} variant="secondary" onClick={() => go(step.address)}>Go to this step</Button>
        <Button icon={X} variant="secondary" onClick={onClose}>Close</Button>
      </div>
      {query.isError && <Banner kind="danger" title="That step could not be run"><p>{saveProblem(query.error)}</p></Banner>}
      {query.isPending && <Skeleton height="10rem" />}
      {result && <Pivot key={result.rowFields.join()} d={d} a={a} limits={limits} result={result} change={change} startClosed={!wide} />}
    </Card>
  )
}
