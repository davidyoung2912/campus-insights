import { useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { SimulatorRunData, SimulatorScenarioData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { FlaskConical, History, Play, Radar, RotateCcw, TriangleAlert } from '../../../shared/ui/icons'
import { MycroftArt } from '../../../shared/ui/MycroftArt'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useRecoverScenario, useRunScenario, useSimulator } from '../hooks/useMycroft'
import { propertyOptions, runStatusView, severityView, whoSentence } from '../logic/mycroftModel'
import { DemoResetCard } from './DemoResetCard'

const when = (iso: string): string => new Date(iso).toLocaleString('en-US', { dateStyle: 'medium', timeStyle: 'short' })

/** The Simulator: change demonstration data on purpose and watch Mycroft notice, tell the right people and recover. Every value is picked from a list. */
export default function MycroftSimulatorScreen() {
  const { user } = useWorkspace()
  const permissions = user?.permissions ?? []
  const allowed = canAdministerData(permissions)
  const canRun = permissions.includes('MYCROFT.SIMULATE')
  const sim = useSimulator()
  if (!allowed) {
    return (
      <>
        <PageHeader title="Simulator" subtext="Demonstration scenarios" icon={FlaskConical} back />
        <div className="page"><Card><MycroftArt pose="mycroft" size={96} /><p>The Simulator is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  const data = sim.data?.data
  return (
    <>
      <PageHeader title="Simulator" subtext="Make a change on purpose and watch it ripple" icon={FlaskConical} back />
      <div className="page">
        <div className="page__section" style={{ textAlign: 'center' }}><MycroftArt pose="searching-together" size={120} /></div>
        {sim.isPending && <p role="status">Loading the scenarios&hellip;</p>}
        {sim.isError && <Banner kind="danger" title="The Simulator could not be loaded">Try again shortly.</Banner>}
        {data && !data.enabled && <Banner kind="info" title="The Simulator is switched off">{data.notice}</Banner>}
        {data?.enabled && (
          <>
            <Banner kind="info" title="Demonstration data only">{data.notice}</Banner>
            {!canRun && <Banner kind="warning" title="You can read the scenarios but not run them">Running a scenario needs the permission to run demonstration data changes.</Banner>}
            {data.scenarios.map((s) => <ScenarioCard key={s.code} scenario={s} canRun={canRun} runs={data.runs.filter((r) => r.scenarioCode === s.code)} />)}
            <section aria-labelledby="runs-heading" className="page__section">
              <h3 id="runs-heading">Recent runs</h3>
              {data.runs.length === 0 ? <p className="muted">Nothing has been run yet.</p> : (
                <ul className="list">
                  {data.runs.map((r) => (
                    <li key={r.id} className="list__row">
                      <strong>{r.scenarioTitle}</strong> <span className={'badge badge--' + runStatusView(r.statusCode).tone}>{runStatusView(r.statusCode).label}</span>
                      <span className="muted"> {r.propertyCode ?? ''} {when(r.startedAtUtc)}</span>
                      {r.effectText && <p className="muted">{r.effectText}</p>}
                    </li>
                  ))}
                </ul>
              )}
            </section>
            <DemoResetCard canFull={permissions.includes('ADMIN.DEMO')} canMycroft={canRun} />
          </>
        )}
      </div>
    </>
  )
}

function ScenarioCard({ scenario: s, canRun, runs }: { scenario: SimulatorScenarioData; canRun: boolean; runs: SimulatorRunData[] }) {
  const needsRecords = s.code === 'STALL_APPLICATIONS' || s.code === 'SLIP_PACE' || s.code === 'EXPENSE_OVERRUN'
  const takesProperty = s.takesProperty
  const choices = propertyOptions(s.properties, needsRecords)
  const usable = choices.filter((c) => !c.disabled)
  const [property, setProperty] = useState('')
  const [count, setCount] = useState(String(s.counts[0] ?? 1))
  const run = useRunScenario()
  const recover = useRecoverScenario()
  const chosen = takesProperty ? property || usable[0]?.value || '' : ''
  const ready = takesProperty ? chosen !== '' : true
  const open = runs.filter((r) => r.canRecover)
  const severity = severityView(s.expectedSeverity)
  const error = run.error ?? recover.error
  return (
    <section aria-labelledby={'sc-' + s.code} className="page__section">
      <h3 id={'sc-' + s.code}>Scenario {s.number}: {s.title}</h3>
      <Card>
        <dl className="facts">
          <div><dt>What will change</dt><dd>{s.whatChanges}</dd></div>
          <div><dt>Who should hear</dt><dd>{whoSentence(s.whoHears)} <span className="muted">At {severity.label.toLowerCase()} severity, from the rule's own audience policy ({s.ruleCode}).</span></dd></div>
          <div><dt>What you should see</dt><dd>{s.whatToWatch}</dd></div>
          <div><dt>Recovery</dt><dd>{s.recoverText}</dd></div>
        </dl>
        {canRun && (
          <form onSubmit={(e) => { e.preventDefault(); if (ready) run.mutate({ scenarioCode: s.code, propertyCode: takesProperty ? chosen : null, count: s.counts.length > 1 ? Number(count) : undefined }) }}>
            {takesProperty && <SelectField label="Property" value={chosen} options={usable} onChange={setProperty} disabled={usable.length === 0} />}
            {takesProperty && usable.length === 0 && <p className="muted">No property has records this scenario can use.</p>}
            {takesProperty && choices.length > usable.length && <p className="muted">{choices.length - usable.length} propert{choices.length - usable.length === 1 ? 'y has' : 'ies have'} nothing usable and {choices.length - usable.length === 1 ? 'is' : 'are'} not listed.</p>}
            {s.counts.length > 1 && <SelectField label="How many applications" value={count} options={s.counts.map((n) => ({ value: String(n), label: String(n) }))} onChange={setCount} />}
            <Button type="submit" icon={Play} disabled={!ready || run.isPending}>{run.isPending ? 'Running…' : 'Run this scenario'}</Button>
          </form>
        )}
        {open.map((r) => (
          <p key={r.id}>
            <Button icon={RotateCcw} variant="secondary" disabled={recover.isPending} onClick={() => recover.mutate(r.id)}>Recover {r.propertyCode ?? 'this run'} ({when(r.startedAtUtc)})</Button>
          </p>
        ))}
        {error && <p role="alert">{isApiError(error) ? error.message : 'The scenario could not be run.'}</p>}
        {run.data && <Banner kind="success" title="The change was made">{run.data.data.effectText}</Banner>}
        <nav aria-label={'After scenario ' + s.number}>
          <LinkButton to={s.watchRoute} variant="secondary" icon={TriangleAlert}>{s.watchLabel}</LinkButton>
          <LinkButton to="/mycroft/activity" variant="secondary" icon={History}>Open the activity timeline</LinkButton>
          <LinkButton to="/mycroft/events" variant="secondary" icon={Radar}>See the captured changes</LinkButton>
        </nav>
      </Card>
    </section>
  )
}
