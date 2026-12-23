import { Link } from 'react-router'
import { Banner } from '../../../shared/ui/Banner'
import { LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Bot, ChartColumn, ClipboardCheck, ShieldCheck, SlidersHorizontal, Sparkles } from '../../../shared/ui/icons'
import { Mascot } from '../../../shared/ui/Mascot'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { outcomeBars } from '../logic/pictures'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { WinstonUsePanel } from '../../../shared/winston/WinstonUsePanel'
import { useMycroftConfiguration, useWinstonAdmin, useWinstonAdminBriefing, useWinstonAdminEvaluation } from '../hooks/useMycroft'
import { byGroup, outcomesByKind } from '../logic/consoleModel'
import { SettingControl } from './SettingControl'

const number = (n: number): string => n.toLocaleString('en-US')

/** How Winston is set up, for the data administrator: whether it answers with the language model or offline, where the key comes from, what it may use and how far it may go. Read-only. */
export default function WinstonAdminScreen() {
  const { user } = useWorkspace()
  const allowed = canAdministerData(user?.permissions ?? [])
  const overview = useWinstonAdmin()
  const config = useMycroftConfiguration()
  const briefing = useWinstonAdminBriefing()
  const evaluation = useWinstonAdminEvaluation()
  const onAsk = useAskAboutMark('Winston administration')
  if (!allowed) {
    return (
      <>
        <PageHeader title="Winston" subtext="How Winston is set up" icon={Bot} />
        <div className="page"><Card><Mascot pose="winston" size={96} /><p>This page is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  const d = overview.data?.data
  return (
    <>
      <PageHeader title="Winston" subtext="How Winston is set up" icon={Bot} />
      <div className="page">
        {overview.isPending && <p role="status">Loading Winston&hellip;</p>}
        {overview.isError && <Banner kind="danger" title="Winston's setup could not be loaded">Try again shortly.</Banner>}
        {d && (
          <>
            <Banner kind={d.enabled ? (d.modeCode === 'MODEL' ? 'success' : 'info') : 'warning'} title={d.enabled ? d.modeLabel : 'Winston is switched off'}>
              {d.enabled ? 'The switches below take effect within seconds and are audited. Everything else here is set in the server configuration.' : 'Every Winston proposal is off. Switch it on under Switches.'}
            </Banner>
            <nav aria-label="Winston sections" className="page__section">
              <a href="#w-switches">Switches</a> · <a href="#w-usage">Usage and budget</a> · <a href="#w-briefing">Briefing and outcomes</a> · <a href="#w-eval">Evaluation</a> · <a href="#w-overview">Overview</a> · <a href="#w-tools">Tools</a> · <a href="#w-limits">Limits</a>
            </nav>
            <section aria-labelledby="w-switches" className="page__section">
              <h3 id="w-switches"><SlidersHorizontal className="btn__icon" aria-hidden="true" /> Switches</h3>
              <p className="muted">The master switch and the prepared steps Winston may offer. Winston never writes anything: a prepared step only opens a form for the person to review and confirm.</p>
              {config.isError && <Banner kind="danger" title="The switches could not be loaded">Try again shortly.</Banner>}
              {config.data && byGroup(config.data.data.items, 'WINSTON').map((i) => <SettingControl key={i.code} item={i} canEdit={config.data.data.canEdit} kinds={config.data.data.proposalKinds} />)}
            </section>
            <section aria-labelledby="w-usage" className="page__section">
              <h3 id="w-usage"><ChartColumn className="btn__icon" aria-hidden="true" /> Usage and budget</h3>
              <WinstonUsePanel />
              <p className="muted">Token use against the limits below is on <Link to="/me/data-health">Data health</Link>. When a limit is reached Winston answers offline instead of failing.</p>
            </section>
            <section aria-labelledby="w-briefing" className="page__section">
              <h3 id="w-briefing">Briefing and outcomes</h3>
              <p className="muted">What people did with the prepared steps in the briefing over the last {briefing.data?.data.windowDays ?? 30} days. Counts only; no person is named.</p>
              {briefing.data && <Picture id="winston-outcomes" data={outcomeBars(briefing.data.data.outcomes)} onAsk={onAsk} />}
              {briefing.data && outcomesByKind(briefing.data.data.outcomes).length === 0 && <p>No step has been confirmed or dismissed yet.</p>}
              {briefing.data && outcomesByKind(briefing.data.data.outcomes).length > 0 && (
                <Card>
                  <table>
                    <thead><tr><th scope="col">Step</th><th scope="col">Confirmed</th><th scope="col">Dismissed</th></tr></thead>
                    <tbody>{outcomesByKind(briefing.data.data.outcomes).map((o) => <tr key={o.kind}><th scope="row">{o.title}</th><td>{o.confirmed}</td><td>{o.dismissed}</td></tr>)}</tbody>
                  </table>
                </Card>
              )}
              {briefing.data && (
                <details>
                  <summary>Starting values that shape the briefing (untuned)</summary>
                  <ul className="list">{briefing.data.data.tuning.map((t) => <li key={t.name} className="list__row"><strong>{t.name}</strong>: {t.value}<p className="muted">{t.meaning}</p></li>)}</ul>
                </details>
              )}
            </section>
            <section aria-labelledby="w-eval" className="page__section">
              <h3 id="w-eval"><ClipboardCheck className="btn__icon" aria-hidden="true" /> Evaluation</h3>
              {evaluation.data && (
                <>
                  <p className="muted">{evaluation.data.data.lastRunNote} Described in <code>{evaluation.data.data.docPath}</code>; {evaluation.data.data.toolCount} tools and {evaluation.data.data.useCaseCount} approved uses are covered.</p>
                  <ul className="list">{evaluation.data.data.checks.map((c) => <li key={c.name} className="list__row"><strong>{c.name}</strong><p className="muted">{c.proves} <code>{c.testClass}</code></p></li>)}</ul>
                  <p className="muted">To run it: <code>{evaluation.data.data.howToRun}</code></p>
                </>
              )}
            </section>
            <section aria-labelledby="w-overview" className="page__section">
              <h3 id="w-overview">Overview</h3>
              <Card>
                <Mascot pose="winston" size={96} />
                <dl className="facts">
                  <div><dt>Answers with</dt><dd>{d.modeCode === 'MODEL' ? 'The language model (' + d.model + ')' : 'Fixed rules, offline'}</dd></div>
                  <div><dt>Key comes from</dt><dd>{d.keySourceLabel}</dd></div>
                  <div><dt>Pages Winston knows</dt><dd>{number(d.pageCount)}</dd></div>
                  <div><dt>Role packs</dt><dd>{number(d.personaPackCount)}</dd></div>
                  <div><dt>Kinds of proposal</dt><dd>{number(d.proposalKindCount)}{d.disabledKinds.length > 0 ? ', ' + d.disabledKinds.length + ' switched off: ' + d.disabledKinds.join(', ') : ', none switched off'}</dd></div>
                </dl>
                <LinkButton to="/me/data-health" variant="secondary" icon={ChartColumn}>See usage on Data health</LinkButton>
              </Card>
            </section>
            <section aria-labelledby="w-tools" className="page__section">
              <h3 id="w-tools">Tools</h3>
              <p className="muted">The only ways Winston reaches data. Each runs as the person asking and reads through the same services as the pages. None takes free text, a query or a write.</p>
              <ul className="list">
                {d.tools.map((t) => <li key={t.name} className="list__row"><strong>{t.name}</strong><p className="muted">{t.description}</p></li>)}
              </ul>
            </section>
            <section aria-labelledby="w-cases" className="page__section">
              <h3 id="w-cases">Approved uses</h3>
              <ul className="list">
                {d.useCases.map((u) => (
                  <li key={u.code} className="list__row">
                    <strong>{u.title}</strong> <span className={'badge badge--' + (u.risk === 'LOW' ? 'good' : 'watch')}>{u.risk === 'LOW' ? 'Low risk' : 'Medium risk'}</span>
                    <p className="muted">{u.control}</p>
                    <p className="muted">Tools: {u.tools.join(', ')}</p>
                  </li>
                ))}
              </ul>
            </section>
            <section aria-labelledby="w-never" className="page__section">
              <h3 id="w-never">What Winston never does</h3>
              <ul className="list">{d.prohibitions.map((p) => <li key={p} className="list__row">{p}</li>)}</ul>
              <LinkButton to="/me/winston" variant="secondary" icon={Sparkles}>Open Ask Winston</LinkButton>
            </section>
            <section aria-labelledby="w-limits" className="page__section">
              <h3 id="w-limits">Limits</h3>
              <Card>
                <dl className="facts">
                  <div><dt>Longest question</dt><dd>{number(d.limits.maxQuestionChars)} characters</dd></div>
                  <div><dt>Tool calls per answer</dt><dd>{number(d.limits.maxToolCalls)}</dd></div>
                  <div><dt>Longest answer</dt><dd>{number(d.limits.maxOutputTokens)} tokens</dd></div>
                  <div><dt>Per person, per day</dt><dd>{number(d.limits.userTokensPerDay)} tokens</dd></div>
                  <div><dt>Per person, per hour</dt><dd>{number(d.limits.userRequestsPerHour)} questions</dd></div>
                  <div><dt>Everyone, per day</dt><dd>{number(d.limits.systemTokensPerDay)} tokens</dd></div>
                </dl>
                <p className="muted"><ShieldCheck className="btn__icon" aria-hidden="true" /> When a limit is reached Winston answers offline instead of failing.</p>
              </Card>
            </section>
          </>
        )}
      </div>
    </>
  )
}
