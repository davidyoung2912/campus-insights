import { Link, useNavigate } from 'react-router'
import { HelperIntroCards } from '../../../shared/helper/HelperIntroCards'
import { PRODUCTS } from '../../../shared/product/product'
import { markPhaseSeen } from '../../../shared/api/livingEndpoints'
import { markLivingIntroSeen } from '../../../shared/welcome/livingIntro'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import { CalendarDays, CircleHelp, Handshake, House, LayoutGrid } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { findPage } from '../domain/livingNav'
import { LIVING_TOGETHER, livingIntroFor } from '../../../shared/living/livingIntros'
import { IntroSections } from '../../../shared/persona/IntroSections'
import { WorkingTogether } from '../../../shared/persona/WorkingTogether'
import { useLiving } from '../hooks/livingContext'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { journeyPicture, journeyPoints } from '../domain/pictures'

const STATUS = { LIVE: null, PREVIEW: 'Preview', PLANNED: 'Planned' } as const

/**
 * The introduction to the resident's current lease phase: what the phase is, what is happening in it, what they need and which pages meet each need. When the server says the
 * phase has just changed it opens with "You are now in ...". Continuing records it as seen on this device and tells the server, so the next sign-in goes straight to Home.
 * Each page's status (live, preview or planned) is read from the server's navigation, so the page never claims more than is built. The words are data in `domain/livingIntros.ts`.
 */
export default function LivingWelcome() {
  const { me, apply } = useLiving()
  const navigate = useNavigate()
  const ask = useHelpAboutPictures()
  if (!me) return null
  const intro = livingIntroFor(me.stage.code)
  const proceed = async () => {
    markLivingIntroSeen(me.stage.code)
    try { apply(await markPhaseSeen()) } catch { /* the device remembers it either way */ }
    void navigate('/living', { replace: true })
  }
  if (!intro) {
    return (
      <>
        <PageHeader title="Welcome" subtext="Your home, one phase at a time" icon={House} />
        <div className="page"><Card><p>There is no introduction for this phase.</p><Button icon={House} onClick={() => void proceed()}>Go to my Home</Button></Card></div>
      </>
    )
  }
  const features = intro.features.map((f) => {
    const found = findPage(f.route, me.tabs)
    return { ...f, status: found ? STATUS[found.page.availability] : f.route === '/living/updates' || f.route === '/living/me' ? null : 'Planned' }
  })
  const unfinished = features.some((f) => f.status)
  const journey = journeyPicture(me.stage, me.profile, me.today)
  const title = me.phaseChanged ? `You are now in ${me.stage.label}` : `Your phase: ${me.stage.label}`
  return (
    <>
      <PageHeader title={me.stage.label} subtext={intro.subtext} icon={House} />
      <div className="page persona">
        <Card hero>
          <div className="persona__hero">
            <div>
              <h2 id="lw-intro">{title}</h2>
              {intro.intro.map((p) => <p key={p}>{p}</p>)}
              <p className="muted">Everything you will see is fictional and synthetic: the buildings, people and dates.{unfinished && ' Pages marked Preview or Planned are not working yet.'}</p>
              <Button icon={House} onClick={() => void proceed()}>Go to my Home</Button>
            </div>
            <Companion pose={me.phaseChanged ? 'celebrate' : intro.pose} size={200} className="persona__art" />
          </div>
        </Card>

        <IntroSections key={me.stage.code} sections={[
          { label: 'This Phase', icon: CalendarDays, content: (<>
        <Picture id="living-welcome-journey" data={journey} points={journeyPoints(journey)} onAsk={ask} />

        <div className="persona__pair">
          <Card labelledBy="lw-happening">
            <h2 id="lw-happening">What is happening now</h2>
            <ul>{intro.happening.map((h) => <li key={h}>{h}</li>)}</ul>
          </Card>
          <Card labelledBy="lw-goals">
            <h2 id="lw-goals">Your goals</h2>
            <ul>{intro.goals.map((g) => <li key={g}>{g}</li>)}</ul>
          </Card>
        </div>

        <Card info labelledBy="lw-needs">
          <h2 id="lw-needs">What you need</h2>
          <ul className="persona__needs">{intro.needs.map((n) => <li key={n}>{n}</li>)}</ul>
        </Card>
          </>) },
          { label: 'What You Get', icon: LayoutGrid, content: (<>
        <section aria-labelledby="lw-features">
          <h2 id="lw-features">How Campus Living meets those needs</h2>
          <ul className="persona__features">
            {features.map((f) => (
              <li key={f.title} className="persona__feature">
                <h3>{f.title}</h3>
                <p>{f.text}</p>
                <p className="persona__where">Find it in: <Link to={f.route}><strong>{f.page}</strong></Link>{f.status && <> <span className="badge badge--neutral">{f.status}</span></>}</p>
              </li>
            ))}
          </ul>
        </section>
          </>) },
          { label: 'Working Together', icon: Handshake, content: <WorkingTogether rows={LIVING_TOGETHER[intro.stageCode] ?? []} /> },
          { label: 'Help And Tools', icon: CircleHelp, content: (<>
        <HelperIntroCards appName={PRODUCTS.living.name} />
          </>) },
        ]} />

        <div className="persona__go">
          <Button icon={House} onClick={() => void proceed()}>Go to my Home</Button>
        </div>
      </div>
    </>
  )
}
