import { Link, useParams } from 'react-router'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { TriangleAlert } from '../../../shared/ui/icons'
import { MycroftArt } from '../../../shared/ui/MycroftArt'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Picture } from '../../../shared/visual/ui/Picture'
import { evidenceGauges, findingTimeline } from '../logic/pictures'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useMycroftAdminFinding } from '../hooks/useMycroft'
import { channelLabel, deliveryStatus } from '../logic/consoleModel'
import { findingStateView, severityView } from '../logic/mycroftModel'

const when = (iso: string): string => new Date(iso).toLocaleString('en-US', { dateStyle: 'medium', timeStyle: 'medium' })
const AUDIENCE: Record<string, string> = { OWNER: 'Owner', ACTION: 'To act', INFORM: 'To know', ESCALATE: 'Escalation' }

/** A finding as the data administrator sees it: its evidence and history, everyone it was addressed to, and every delivery with its result. A person sees only their own view, at /findings/:id. */
export default function MycroftFindingAdminScreen() {
  const { findingId = '' } = useParams()
  const { user } = useWorkspace()
  const allowed = canAdministerData(user?.permissions ?? [])
  const finding = useMycroftAdminFinding(findingId)
  if (!allowed) {
    return (
      <>
        <PageHeader title="Finding" subtext="Audience and delivery" icon={TriangleAlert} back />
        <div className="page"><Card><MycroftArt pose="mycroft" size={96} /><p>Mycroft is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  const d = finding.data?.data
  return (
    <>
      <PageHeader title={d ? d.finding.title : 'Finding'} subtext="Audience and delivery, as the administrator sees them" icon={TriangleAlert} back />
      <div className="page">
        {finding.isPending && <p role="status">Loading the finding&hellip;</p>}
        {finding.isError && <Banner kind="danger" title="That finding could not be loaded">It may not exist. Go back to the findings list.</Banner>}
        {d && (
          <>
            <Banner kind="info" title="Viewing as administrator">You see every finding whatever its scope. The people below see it only inside their own scope and permissions.</Banner>
            <Card>
              <p><span className={'badge badge--' + severityView(d.finding.severity).tone}>{severityView(d.finding.severity).label}</span> <span className={'badge badge--' + findingStateView(d.finding.state).tone}>{findingStateView(d.finding.state).label}</span></p>
              <p>{d.finding.summary}</p>
              <p className="muted"><Link to={'/mycroft/rules/' + d.finding.ruleCode}>{d.finding.ruleCode}</Link> {d.finding.ruleName}. {d.finding.propertyCode ?? 'Portfolio'}. Opened {when(d.finding.openedAtUtc)}, checked {when(d.finding.lastEvaluatedAtUtc)}, seen {d.finding.occurrenceCount} {d.finding.occurrenceCount === 1 ? 'time' : 'times'}.</p>
              {d.finding.qualifiedReason && <p className="muted">{d.finding.qualifiedReason}</p>}
            </Card>
            <Picture id="admin-finding-readings" data={evidenceGauges(d.evidence)} />
            <Picture id="admin-finding-changes" data={findingTimeline(d.history)} />
            <section aria-labelledby="fa-audience" className="page__section">
              <h3 id="fa-audience">Who it was addressed to</h3>
              {d.audience.length === 0 ? <p>Nobody. This finding was kept and no one was told.</p> : (
                <Card>
                  <div style={{ overflowX: 'auto' }}>
                    <table>
                      <thead><tr><th scope="col">Person</th><th scope="col">Role</th><th scope="col">Class</th><th scope="col">First opened</th><th scope="col">Acknowledged</th></tr></thead>
                      <tbody>{d.audience.map((a) => <tr key={a.personName + a.roleCode}><th scope="row">{a.personName}</th><td>{a.roleCode}</td><td>{AUDIENCE[a.audienceClass] ?? a.audienceClass}</td><td>{a.firstSeenAtUtc ? when(a.firstSeenAtUtc) : 'Not yet'}</td><td>{a.acknowledged ? 'Yes' : 'No'}</td></tr>)}</tbody>
                    </table>
                  </div>
                </Card>
              )}
            </section>
            <section aria-labelledby="fa-deliveries" className="page__section">
              <h3 id="fa-deliveries">Deliveries</h3>
              {d.deliveries.length === 0 ? <p>Nothing was sent about this finding.</p> : (
                <ul className="list">
                  {d.deliveries.map((x, n) => (
                    <li key={x.personName + x.channelCode + n} className="list__row">
                      <strong>{x.personName}</strong> by {channelLabel(x.channelCode)} <span className={'badge badge--' + deliveryStatus(x.statusCode).tone}>{deliveryStatus(x.statusCode).label}</span>
                      <span className="muted"> sent {when(x.createdAtUtc)}{x.readAtUtc ? ', read ' + when(x.readAtUtc) : x.deliveredAtUtc ? ', not read yet' : ''}</span>
                      {x.failureText && <p className="muted">{x.failureText}</p>}
                    </li>
                  ))}
                </ul>
              )}
            </section>
            <section aria-labelledby="fa-evidence" className="page__section">
              <h3 id="fa-evidence">Evidence</h3>
              <ul className="list">
                {d.evidence.map((e) => (
                  <li key={e.sequence} className="list__row"><strong>{e.label}</strong>{' '}{e.actual ?? 'no value'} {e.unit}{e.threshold !== null && e.threshold !== undefined ? ' against ' + e.threshold : ''}<span className="muted"> {e.period ?? ''} as of {when(e.asOfUtc)}</span>{e.limitation && <p className="muted">{e.limitation}</p>}</li>
                ))}
              </ul>
            </section>
            <section aria-labelledby="fa-history" className="page__section">
              <h3 id="fa-history">History</h3>
              <ul className="list">{d.history.map((h, n) => <li key={h.occurredAtUtc + n} className="list__row">{when(h.occurredAtUtc)}: {h.fromState ? findingStateView(h.fromState).label + ' to ' : ''}{findingStateView(h.toState).label}<span className="muted"> {h.reason}</span></li>)}</ul>
            </section>
          </>
        )}
      </div>
    </>
  )
}
