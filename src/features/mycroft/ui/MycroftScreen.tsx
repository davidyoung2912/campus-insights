import { useState } from 'react'
import { Link } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { MycroftOverview, MycroftSource } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field } from '../../../shared/ui/Field'
import { FlaskConical, History, ListChecks, Pause, Play, Radar, RotateCcw, Send, Settings, TriangleAlert, Workflow } from '../../../shared/ui/icons'
import { MycroftArt } from '../../../shared/ui/MycroftArt'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { overviewMap } from '../logic/pictures'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useCapturePause, useRebaseline, useMycroftActivitySummary, useMycroftOverview, useMycroftSources } from '../hooks/useMycroft'
import { agentView, attentionItems, barHeights, changedText, durationText, findingTotals, healthSentence, shortLsn, sortWorkers, sourceStateView, workerView } from '../logic/mycroftModel'

const Badge = ({ view }: { view: { label: string; tone: string } }) => <span className={`badge badge--${view.tone}`}>{view.label}</span>

const BANNER_KIND = { good: 'success', watch: 'warning', bad: 'danger', info: 'info', neutral: 'info' } as const

/** Mycroft for the data administrator: is capture running, which sources are watched and how far each has been read, and whether every worker is alive. */
export default function MycroftScreen() {
  const { user } = useWorkspace()
  const allowed = canAdministerData(user?.permissions ?? [])
  const overview = useMycroftOverview()
  const sources = useMycroftSources()
  const summary = useMycroftActivitySummary()
  const onAsk = useAskAboutMark('Mycroft')
  if (!allowed) {
    return (
      <>
        <PageHeader title="Mycroft" subtext="Capture, sources and workers" icon={Radar} />
        <div className="page"><Card><MycroftArt pose="mycroft" size={96} /><p>Mycroft is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  return (
    <>
      <PageHeader title="Mycroft" subtext="What Mycroft watches, and whether it is working" icon={Radar} />
      <div className="page">
        <nav aria-label="Mycroft sections" className="page__section">
          <LinkButton to="/mycroft/events" variant="secondary" icon={ListChecks}>Events and quarantine</LinkButton>
          <LinkButton to="/mycroft/findings" variant="secondary" icon={TriangleAlert}>Findings and monitors</LinkButton>
          <LinkButton to="/mycroft/activity" variant="secondary" icon={History}>Activity</LinkButton>
          <LinkButton to="/mycroft/delivery" variant="secondary" icon={Send}>Delivery</LinkButton>
          <LinkButton to="/mycroft/simulator" variant="secondary" icon={FlaskConical}>Simulator</LinkButton>
          <LinkButton to="/mycroft/configuration" variant="secondary" icon={Settings}>Configuration</LinkButton>
          {user?.permissions.includes('AUTOMATION.MANAGE') && <LinkButton to="/work/automations" variant="secondary" icon={Workflow}>Automation builder</LinkButton>}
        </nav>
        {overview.isPending && <p role="status">Loading Mycroft&hellip;</p>}
        {overview.isError && <Banner kind="danger" title="Mycroft could not be loaded">Try again shortly.</Banner>}
        {overview.data && <Picture id="mycroft-map" data={overviewMap(overview.data.data)} onAsk={onAsk} />}
        {overview.data && <Overview data={overview.data.data} />}
        <Attention overview={overview.data?.data} summary={summary.data?.data} />
        {summary.data && <FindingsTiles summary={summary.data.data} />}
        <section aria-labelledby="sources-heading" className="page__section">
          <h3 id="sources-heading">Sources</h3>
          <p className="muted">Each source is a table whose changes are captured. Only the columns listed here are copied; free text and personal data never are.</p>
          {sources.isError && <p role="alert">Sources could not be loaded.</p>}
          {sources.data && <SourcesTable items={sources.data.data.items} />}
        </section>
      </div>
    </>
  )
}

type Summary = NonNullable<ReturnType<typeof useMycroftActivitySummary>['data']>['data']

/** What needs attention first. Silent when nothing does. */
function Attention({ overview, summary }: { overview: MycroftOverview | undefined; summary: Summary | undefined }) {
  const items = attentionItems(overview, summary)
  if (items.length === 0) return null
  return (
    <section aria-labelledby="attention-heading" className="page__section">
      <h3 id="attention-heading">Needs attention</h3>
      <ul className="list">
        {items.map((i) => (
          <li key={i.text} className="list__row">
            <span className={'badge badge--' + i.tone}>{i.tone === 'bad' ? 'Act' : 'Watch'}</span> {i.to ? <Link to={i.to}>{i.text}</Link> : i.text}
          </li>
        ))}
      </ul>
    </section>
  )
}

/** Findings by state and the last 24 hours as two small bar strips (captured changes, finding changes). The numbers are in the label for anyone who cannot see the bars. */
function FindingsTiles({ summary }: { summary: Summary }) {
  const t = findingTotals(summary.findings)
  return (
    <section aria-labelledby="findings-tiles-heading" className="page__section">
      <h3 id="findings-tiles-heading">Findings and the last 24 hours</h3>
      <Card>
        <dl className="facts">
          <div><dt>Open now</dt><dd>{t.open.toLocaleString('en-US')} ({t.urgent.toLocaleString('en-US')} high or critical)</dd></div>
          <div><dt>Recovered</dt><dd>{t.recovered.toLocaleString('en-US')}</dd></div>
          <div><dt>Bell items that failed</dt><dd>{summary.failedDeliveries.toLocaleString('en-US')}</dd></div>
        </dl>
        <Strip label="Changes captured, per hour" buckets={summary.changeBuckets} />
        <Strip label="Finding changes, per hour" buckets={summary.findingBuckets} />
      </Card>
    </section>
  )
}

function Strip({ label, buckets }: { label: string; buckets: readonly number[] }) {
  const heights = barHeights(buckets)
  const total = buckets.reduce((a, b) => a + b, 0)
  return (
    <figure className="strip">
      <div role="img" aria-label={label + ': ' + total + ' in the last 24 hours'} className="strip__bars">
        {heights.map((h, i) => <span key={i} className="strip__bar" style={{ height: h + '%' }} />)}
      </div>
      <figcaption className="muted">{label} ({total.toLocaleString('en-US')} in 24 hours, oldest on the left)</figcaption>
    </figure>
  )
}

/** Re-baseline: the next scan of every rule stores what already exists as a baseline and tells nobody. The typed word keeps it from being pressed by accident. */
function RebaselineCard() {
  const [typed, setTyped] = useState('')
  const rebaseline = useRebaseline()
  return (
    <Card>
      <h4>Re-baseline</h4>
      <p className="muted">After a big change to the demonstration data, existing conditions would all look new. Re-baselining stores them as the starting point, so only what changes afterwards raises a finding. Findings that are already live carry on.</p>
      <form onSubmit={(e) => { e.preventDefault(); if (typed === 'REBASELINE') rebaseline.mutate(typed, { onSuccess: () => setTyped('') }) }}>
        <Field label="Type REBASELINE to confirm" value={typed} onChange={(e) => setTyped(e.target.value)} autoComplete="off" autoCapitalize="characters" spellCheck={false} />
        <Button type="submit" icon={RotateCcw} variant="secondary" disabled={typed !== 'REBASELINE' || rebaseline.isPending}>{rebaseline.isPending ? 'Queuing…' : 'Re-baseline every rule'}</Button>
      </form>
      {rebaseline.isError && <p role="alert">{isApiError(rebaseline.error) ? rebaseline.error.message : 'The re-baseline could not be queued.'}</p>}
      {rebaseline.data && <Banner kind="success" title="Queued">{rebaseline.data.data.rulesQueued} rule{rebaseline.data.data.rulesQueued === 1 ? '' : 's'} will take a fresh baseline on their next scan.</Banner>}
    </Card>
  )
}

function Overview({ data }: { data: MycroftOverview }) {
  const pause = useCapturePause()
  const health = healthSentence(data)
  const c = data.capture
  const paused = c.agentState === 'PAUSED'
  return (
    <>
      <Banner kind={BANNER_KIND[health.tone]} title={health.text} />
      <section aria-labelledby="capture-heading" className="page__section">
        <h3 id="capture-heading">Capture</h3>
        <Card>
          <p><strong>{c.providerLabel}</strong></p>
          {!c.verified && c.agentState !== 'NOT_INSTALLED' && <p className="muted">This provider has not been checked against a live instance yet.</p>}
          <dl className="facts">
            <div><dt>Agent</dt><dd><Badge view={agentView(c.agentState)} /></dd></div>
            <div><dt>Changes waiting to be read</dt><dd>{c.pendingChanges.toLocaleString('en-US')}</dd></div>
            <div><dt>Oldest waiting change</dt><dd>{durationText(c.lagSeconds)}</dd></div>
            <div><dt>Events accepted</dt><dd>{data.eventsTotal.toLocaleString('en-US')} ({data.eventsLastHour.toLocaleString('en-US')} in the last hour)</dd></div>
            <div><dt>Waiting to be processed</dt><dd>{data.eventsAwaiting.toLocaleString('en-US')}</dd></div>
            <div><dt>Set aside for review</dt><dd>{data.quarantined.toLocaleString('en-US')}</dd></div>
          </dl>
          {c.canPause && (
            <>
              <Button icon={paused ? Play : Pause} variant="secondary" disabled={pause.isPending} onClick={() => pause.mutate(!paused)}>
                {paused ? 'Resume capture agent' : 'Pause capture agent'}
              </Button>
              <p className="muted">Pausing freezes what Mycroft can see while data changes continue, as when a real capture job is stopped.</p>
              {pause.isError && <p role="alert">{isApiError(pause.error) ? pause.error.message : 'The capture agent could not be changed.'}</p>}
            </>
          )}
        </Card>
      </section>
      {c.canPause && (
        <section aria-labelledby="baseline-heading" className="page__section">
          <h3 id="baseline-heading">Baseline</h3>
          <RebaselineCard />
        </section>
      )}
      <section aria-labelledby="workers-heading" className="page__section">
        <h3 id="workers-heading">Workers</h3>
        {data.workers.length === 0 ? (
          <p className="muted">No worker has reported yet.</p>
        ) : (
          <ul className="list">
            {sortWorkers(data.workers).map((w) => (
              <li key={w.workerCode} className="list__row">
                <strong>{w.stageCode}</strong> <Badge view={workerView(w.stateCode)} />
                <span className="muted"> last ran {durationText(w.ageSeconds)} ago, {w.tickCount.toLocaleString('en-US')} runs</span>
                {w.lastErrorText && <p className="muted">Last error: {w.lastErrorText}</p>}
              </li>
            ))}
          </ul>
        )}
      </section>
    </>
  )
}

function SourcesTable({ items }: { items: MycroftSource[] }) {
  return (
    <ManagedTable
      tableId="mycroft-sources"
      title="Registered sources"
      guideOnly
      columns={[
        { key: 'source', label: 'Source', dataType: 'TEXT' },
        { key: 'table', label: 'Table', dataType: 'TEXT' },
        { key: 'state', label: 'State', dataType: 'TEXT' },
        { key: 'events', label: 'Events', dataType: 'NUMBER' },
        { key: 'position', label: 'Read up to', dataType: 'TEXT' },
        { key: 'columns', label: 'Captured columns', dataType: 'TEXT' },
      ]}
      rows={items.map((s) => ({
        id: s.sourceCode,
        code: s.stateCode,
        source: s.sourceCode,
        table: s.tableName,
        state: sourceStateView(s.stateCode).label,
        events: s.eventCount,
        position: s.checkpoint ? shortLsn(s.checkpoint.lsn) : 'Not started',
        columns: changedText(s.columns.map((c) => c.columnName)),
      }))}
      rowKey={(r) => String(r.id)}
      renderCell={(c, r) => {
        if (c.key === 'state') return <Badge view={sourceStateView(String(r.code))} />
        if (c.key === 'events') return (r.events as number).toLocaleString('en-US')
        if (c.key === 'source') return <><strong>{String(r.source)}</strong><br /><span className="muted">{items.find((s) => s.sourceCode === r.source)?.purpose}</span></>
        return undefined
      }}
    />
  )
}
