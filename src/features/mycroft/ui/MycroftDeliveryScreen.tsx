import { useState } from 'react'
import { Link } from 'react-router'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { Send } from '../../../shared/ui/icons'
import { MycroftArt } from '../../../shared/ui/MycroftArt'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { deliveryBars } from '../logic/pictures'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useMycroftDelivery } from '../hooks/useMycroft'
import { channelLabel, deliverySentence, deliveryStatus } from '../logic/consoleModel'

const WINDOWS = [{ value: '24', label: 'Last 24 hours' }, { value: '72', label: 'Last 3 days' }, { value: '168', label: 'Last 7 days' }]
const when = (iso: string): string => new Date(iso).toLocaleString('en-US', { dateStyle: 'medium', timeStyle: 'short' })

/** Whether findings reached people: counts by channel and state, failures, what each person was sent, live connections and the depth of the change feed. */
export default function MycroftDeliveryScreen() {
  const { user } = useWorkspace()
  const allowed = canAdministerData(user?.permissions ?? [])
  const [hours, setHours] = useState('24')
  const delivery = useMycroftDelivery(Number(hours))
  const onAsk = useAskAboutMark('Mycroft delivery')
  if (!allowed) {
    return (
      <>
        <PageHeader title="Mycroft delivery" subtext="How findings reach people" icon={Send} back />
        <div className="page"><Card><MycroftArt pose="mycroft" size={96} /><p>Mycroft is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  const d = delivery.data?.data
  const sentence = d ? deliverySentence(d.counts, d.oldestPendingAtUtc ?? null, delivery.dataUpdatedAt) : null
  return (
    <>
      <PageHeader title="Mycroft delivery" subtext="How findings reach people" icon={Send} back />
      <div className="page">
        <SelectField label="Window" value={hours} options={WINDOWS} onChange={setHours} />
        {delivery.isPending && <p role="status">Loading delivery&hellip;</p>}
        {delivery.isError && <Banner kind="danger" title="Delivery could not be loaded">Try again shortly.</Banner>}
        {d && sentence && (
          <>
            <Banner kind={sentence.tone === 'bad' ? 'danger' : sentence.tone === 'watch' ? 'warning' : sentence.tone === 'good' ? 'success' : 'info'} title={sentence.text}>
              {d.hubConnections} live {d.hubConnections === 1 ? 'connection is' : 'connections are'} open. The bell and Alerts always show a finding on the next refresh, whether or not a live hint arrived.
            </Banner>
            <Picture id="mycroft-delivery" data={deliveryBars(d.counts)} onAsk={onAsk} />
            <section aria-labelledby="dl-counts" className="page__section">
              <h3 id="dl-counts">Sent, by channel</h3>
              {d.counts.length === 0 ? <p>Nothing was sent in this window.</p> : (
                <Card>
                  <table>
                    <thead><tr><th scope="col">Channel</th><th scope="col">State</th><th scope="col">Count</th></tr></thead>
                    <tbody>{d.counts.map((c) => <tr key={c.channelCode + c.statusCode}><th scope="row">{channelLabel(c.channelCode)}</th><td><span className={'badge badge--' + deliveryStatus(c.statusCode).tone}>{deliveryStatus(c.statusCode).label}</span></td><td>{c.total}</td></tr>)}</tbody>
                  </table>
                </Card>
              )}
            </section>
            <section aria-labelledby="dl-feed" className="page__section">
              <h3 id="dl-feed">Change feed</h3>
              <p className="muted">Every person&apos;s change cursor reads from here, so nothing is lost when a live hint is missed.</p>
              <Card>
                <dl className="facts">
                  <div><dt>Rows kept</dt><dd>{d.feed.total.toLocaleString('en-US')}</dd></div>
                  <div><dt>Added in the last day</dt><dd>{d.feed.lastDay.toLocaleString('en-US')}</dd></div>
                  <div><dt>Oldest row</dt><dd>{d.feed.oldestAtUtc ? when(d.feed.oldestAtUtc) : 'None'}</dd></div>
                </dl>
              </Card>
            </section>
            <section aria-labelledby="dl-failures" className="page__section">
              <h3 id="dl-failures">Failures</h3>
              {d.failures.length === 0 ? <p><MycroftArt pose="mycroft-thumbs-up" size={48} /> No delivery failed in this window.</p> : (
                <ul className="list">
                  {d.failures.map((f, n) => (
                    <li key={f.findingId + n} className="list__row">
                      <Link to={'/mycroft/findings/' + f.findingId}><strong>{f.ruleCode}</strong></Link> to {f.personName} by {channelLabel(f.channelCode)}, {when(f.createdAtUtc)}
                      {f.failureText && <p className="muted">{f.failureText}</p>}
                    </li>
                  ))}
                </ul>
              )}
            </section>
            <section aria-labelledby="dl-people" className="page__section">
              <h3 id="dl-people">By person</h3>
              {d.people.length === 0 ? <p>Nobody was sent anything in this window.</p> : (
                <Card>
                  <div style={{ overflowX: 'auto' }}>
                    <table>
                      <thead><tr><th scope="col">Person</th><th scope="col">Role</th><th scope="col">Bell</th><th scope="col">Briefing</th><th scope="col">Failed</th><th scope="col">Unread</th></tr></thead>
                      <tbody>{d.people.map((p) => <tr key={p.personName}><th scope="row">{p.personName}</th><td>{p.roleCode ?? ''}</td><td>{p.bell}</td><td>{p.briefing}</td><td>{p.failed}</td><td>{p.unread}</td></tr>)}</tbody>
                    </table>
                  </div>
                </Card>
              )}
            </section>
          </>
        )}
      </div>
    </>
  )
}
