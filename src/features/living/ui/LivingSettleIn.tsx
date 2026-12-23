import { Link } from 'react-router'
import { Banner } from '../../../shared/ui/Banner'
import { LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import { Bell, BookOpen, DoorOpen, KeyRound, Smartphone, Wrench } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { statusTone, STATUS_LABELS } from '../domain/touchpointView'
import { CONTACTS, FIRST_48 } from '../domain/moveIn'
import { useLiving } from '../hooks/livingContext'
import { useTouchpointList } from '../hooks/useTouchpoints'
import { LivePage, type LiveProps } from './LivePage'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { firstDaysPicture, keysPicture } from '../domain/residentPictures'

/** The pages that need no resident data of their own: the first 48 hours, building contacts, keys (simulated) and the settled-in question. */
export default function LivingSettleIn({ tab, page }: LiveProps) {
  const { me } = useLiving()
  const pulses = useTouchpointList('PULSE', 'all')
  const ask = useHelpAboutPictures()
  if (page.key === 'first-48-hours') {
    return (
      <LivePage tab={tab} page={page} subtext="What to do in your first two days">
        <Picture id="living-first-48" data={firstDaysPicture()} points={[]} onAsk={ask} />
        <Card labelledBy="lv-48-h">
          <div className="living-hello">
            <Companion pose="hello" size={96} />
            <div><h2 id="lv-48-h">Welcome home</h2><p>Six things that make the first two days easy. The details are for this demonstration building.</p></div>
          </div>
          <ol className="living-guide">{FIRST_48.map((s) => <li key={s.title}><strong>{s.title}.</strong> {s.text}</li>)}</ol>
        </Card>
        <p className="row"><LinkButton icon={BookOpen} to="/living/move-in/settle-in/pulse" variant="secondary">Tell us how it is going</LinkButton></p>
      </LivePage>
    )
  }
  if (page.key === 'pulse') {
    const items = (pulses.data?.items ?? []).filter((i) => i.templateCode === 'PULSE_SETTLED_IN')
    return (
      <LivePage tab={tab} page={page} subtext="One tap tells the building how you are doing">
        <Card labelledBy="lv-pulse-page-h">
          <h2 id="lv-pulse-page-h">Settled in?</h2>
          {pulses.status === 'pending' && <PageLoading label="Looking for your question" />}
          {pulses.status === 'success' && items.length === 0 && <p>No question is waiting. When the building asks how you are settling in, it appears here and in your updates.</p>}
          <ul className="living-updates">
            {items.map((i) => (
              <li key={i.id}>
                <Link to={`/living/updates/${i.id}`} className="card living-update">
                  <Bell aria-hidden="true" className="living-update__icon" />
                  <span className="living-update__text"><strong>{i.title}</strong><span className="muted">{i.body}</span></span>
                  <span className={`badge badge--${statusTone(i.status)}`}>{STATUS_LABELS[i.status] ?? i.status}</span>
                </Link>
              </li>
            ))}
          </ul>
        </Card>
      </LivePage>
    )
  }
  if (page.key === 'keys') {
    const before = me?.stage.code === 'PRE_ARRIVAL'
    const reportRoute = me?.tabs.flatMap((t) => t.pages).find((p) => p.key === 'report')?.route
    return (
      <LivePage tab={tab} page={page} subtext="How you get into your home">
        <Banner kind="info" title="Simulated access"><p>No real door opens from this app. The access status below shows how it would read.</p></Banner>
        <Picture id="living-keys" data={keysPicture()} points={[]} onAsk={ask} />
        <Card labelledBy="lv-keys-h">
          <h2 id="lv-keys-h">Your door access</h2>
          <p><KeyRound aria-hidden="true" focusable="false" className="btn__icon" /> <span className={`badge badge--${before ? 'neutral' : 'good'}`}>{before ? 'Starts on move-in day' : 'Active (simulated)'}</span></p>
          <ul>
            <li>Collect your keys and building card from the front desk on move-in day. Bring your photo card.</li>
            <li>Keys are signed for once. Lost keys are replaced at the front desk, and a replacement may carry a fee.</li>
            <li><Smartphone aria-hidden="true" focusable="false" className="btn__icon" /> Phone-based door access is not part of this demonstration.</li>
          </ul>
        </Card>
        <Card labelledBy="lv-keyhelp-h">
          <h2 id="lv-keyhelp-h">If you cannot get in</h2>
          <p>Go to the front desk with your photo card. Staff check who you are and help you in person. This app cannot unlock a door.</p>
          {reportRoute && <p className="row"><LinkButton icon={Wrench} variant="secondary" to={`${reportRoute}?category=LOCK_KEY`}>Report a lock or key problem</LinkButton></p>}
        </Card>
      </LivePage>
    )
  }
  return (
    <LivePage tab={tab} page={page} subtext="Who to ask for what">
      <Banner kind="info" title="Demonstration contacts"><p>These are the kinds of contact a building gives you. In this demonstration they are made up, and nothing here sends a message.</p></Banner>
      <Card labelledBy="lv-contacts-h">
        <h2 id="lv-contacts-h">Building contacts</h2>
        <ul className="living-contacts">
          {CONTACTS.map((c) => <li key={c.name}><DoorOpen aria-hidden="true" focusable="false" className="btn__icon" /> <span><strong>{c.name}</strong> <span className="muted">{c.role}</span><br />{c.how}</span></li>)}
        </ul>
        <p className="muted">In an emergency, call your local emergency number first.</p>
      </Card>
    </LivePage>
  )
}
