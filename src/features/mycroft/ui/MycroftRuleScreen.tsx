import { useParams } from 'react-router'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { TriangleAlert } from '../../../shared/ui/icons'
import { MycroftArt } from '../../../shared/ui/MycroftArt'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { ruleMap, ruleStateBars } from '../logic/pictures'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useMycroftRule } from '../hooks/useMycroft'
import { prettyJson } from '../logic/consoleModel'
import { findingStateView, outcomeText, ruleStateText } from '../logic/mycroftModel'

const when = (iso: string): string => new Date(iso).toLocaleString('en-US', { dateStyle: 'medium', timeStyle: 'medium' })

/** One monitor in full: what it is, its versions with the thresholds as stored, the captured sources that can change its answer, its latest checks and its findings by state. Read-only until rules can be edited (M10). */
export default function MycroftRuleScreen() {
  const { ruleCode = '' } = useParams()
  const { user } = useWorkspace()
  const allowed = canAdministerData(user?.permissions ?? [])
  const rule = useMycroftRule(ruleCode)
  const onAsk = useAskAboutMark('Mycroft monitor')
  if (!allowed) {
    return (
      <>
        <PageHeader title="Monitor" subtext="One monitor in detail" icon={TriangleAlert} back />
        <div className="page"><Card><MycroftArt pose="mycroft" size={96} /><p>Mycroft is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  const d = rule.data?.data
  const state = d ? ruleStateText(d.rule) : null
  return (
    <>
      <PageHeader title={d ? d.rule.ruleCode : 'Monitor'} subtext={d ? d.rule.ruleName : 'One monitor in detail'} icon={TriangleAlert} back />
      <div className="page">
        {rule.isPending && <p role="status">Loading the monitor&hellip;</p>}
        {rule.isError && <Banner kind="danger" title="That monitor could not be loaded">It may not exist. Go back to the monitors list.</Banner>}
        {d && state && (
          <>
            <Picture id="rule-map" data={ruleMap(d)} onAsk={onAsk} />
            <Picture id="rule-states" data={ruleStateBars(d.findingsByState)} onAsk={onAsk} />
            <section aria-labelledby="r-summary" className="page__section">
              <h3 id="r-summary">Summary</h3>
              <Card>
                <dl className="facts">
                  <div><dt>Status</dt><dd><span className={'badge badge--' + state.tone}>{state.text}</span></dd></div>
                  <div><dt>Family</dt><dd>{d.rule.familyCode}</dd></div>
                  <div><dt>Owner</dt><dd>{d.rule.ownerRoleCode ?? 'Not set'}</dd></div>
                  <div><dt>Open findings</dt><dd>{d.rule.findingsOpen} of {d.rule.findingsTotal}</dd></div>
                  <div><dt>Last evaluated</dt><dd>{d.rule.lastEvaluatedAtUtc ? when(d.rule.lastEvaluatedAtUtc) : 'Not yet'} ({outcomeText(d.rule.lastOutcome)})</dd></div>
                </dl>
                {d.rule.limitation && <p className="muted">{d.rule.limitation}</p>}
              </Card>
            </section>
            <section aria-labelledby="r-versions" className="page__section">
              <h3 id="r-versions">Versions</h3>
              <p className="muted">Thresholds, windows and the audience policy as stored. They are starting values and are not tuned. A version cannot be changed here yet.</p>
              {d.versions.length === 0 && <p>This monitor has no version yet.</p>}
              {d.versions.map((v) => (
                <Card key={v.versionNumber}>
                  <h4>Version {v.versionNumber} <span className="badge badge--info">{v.stateCode}</span></h4>
                  <p className="muted">{v.evaluatorCode}, {v.modeCode}, trust policy {v.trustPolicy}. Created {when(v.createdAtUtc)}{v.approvedAtUtc ? ', approved ' + when(v.approvedAtUtc) : ''}.</p>
                  <details>
                    <summary>Thresholds</summary>
                    <pre className="code">{prettyJson(v.parametersJson)}</pre>
                  </details>
                  <details>
                    <summary>Who is told</summary>
                    <pre className="code">{prettyJson(v.audiencePolicyJson)}</pre>
                  </details>
                </Card>
              ))}
            </section>
            <section aria-labelledby="r-deps" className="page__section">
              <h3 id="r-deps">What can change its answer</h3>
              {d.dependencies.length === 0 ? <p>No captured source is registered for this monitor.</p> : (
                <ul className="list">{d.dependencies.map((x) => <li key={x.sourceCode + (x.columnName ?? '')} className="list__row"><strong>{x.sourceCode}</strong> {x.columnName ?? 'any captured column'} <span className="muted">({x.modeCode})</span></li>)}</ul>
              )}
            </section>
            <section aria-labelledby="r-runs" className="page__section">
              <h3 id="r-runs">Latest checks</h3>
              {d.recentRuns.length === 0 ? <p>It has not been evaluated yet.</p> : (
                <ul className="list">{d.recentRuns.map((r, n) => <li key={r.completedAtUtc + n} className="list__row">{when(r.completedAtUtc)} <span className="muted">{outcomeText(r.outcomeCode)}</span></li>)}</ul>
              )}
            </section>
            <section aria-labelledby="r-states" className="page__section">
              <h3 id="r-states">Findings by state</h3>
              {d.findingsByState.length === 0 ? <p>It has raised no finding.</p> : (
                <ul className="list">{d.findingsByState.map((s) => <li key={s.stateCode} className="list__row"><span className={'badge badge--' + findingStateView(s.stateCode).tone}>{findingStateView(s.stateCode).label}</span> {s.total}</li>)}</ul>
              )}
            </section>
          </>
        )}
      </div>
    </>
  )
}
