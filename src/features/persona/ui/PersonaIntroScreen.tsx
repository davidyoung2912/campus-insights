import { useMinimumDuration } from '../../../shared/hooks/useMinimumDuration'
import { useNavigate } from 'react-router'
import { markPersonaIntroSeen } from '../../../shared/welcome/personaIntro'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { House } from '../../../shared/ui/icons'
import { Mascot } from '../../../shared/ui/Mascot'
import { NotFound } from '../../../shared/ui/NotFound'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { personaFitFor, personaIntroFor, toolsFor, winstonFor } from '../domain/personaIntros'

/**
 * The first-sign-in introduction for the active persona: who they are, what they are responsible for and aim for, what they need, and the features
 * that meet each need. Continuing marks it seen on this device, so the next
 * sign-in goes straight to Home until Reset Demonstration clears the flag. The words are data in `domain/personaIntros.ts`.
 */
export default function PersonaIntroScreen() {
  const { activePersona, status } = useWorkspace()
  const navigate = useNavigate()
  const loading = useMinimumDuration(!activePersona && status.workspace === 'pending')
  if (loading) return (
    <>
      <PageHeader title="Welcome" subtext="Getting your introduction ready" icon={House} />
      <PageLoading label="Loading your introduction" />
    </>
  )
  const intro = personaIntroFor(activePersona)
  if (!intro) return <NotFound />
  const fit = personaFitFor(intro.code)
  const proceed = () => {
    markPersonaIntroSeen(intro.code)
    void navigate('/', { replace: true })
  }
  return (
    <>
      <PageHeader title={intro.name} subtext={intro.subtext} icon={House} />
      <div className="page persona">
        <Card hero>
          <div className="persona__hero">
            <div>
              <h2 id="pi-intro">Welcome to Campus Insights</h2>
              {intro.intro.map((p) => <p key={p}>{p}</p>)}
              <p className="muted">Everything you will see is fictional and synthetic: the properties, universities, people and figures. Nothing describes a real company.</p>
              <Button icon={House} onClick={proceed}>Go to my Home</Button>
            </div>
            <Mascot pose={intro.pose} size={200} className="persona__art" />
          </div>
        </Card>

        <div className="persona__pair">
          <Card labelledBy="pi-resp">
            <h2 id="pi-resp">Your key responsibilities</h2>
            <ul>{intro.responsibilities.map((r) => <li key={r}>{r}</li>)}</ul>
          </Card>
          <Card labelledBy="pi-goals">
            <h2 id="pi-goals">Your goals</h2>
            <ul>{intro.goals.map((g) => <li key={g}>{g}</li>)}</ul>
          </Card>
        </div>

        <Card info labelledBy="pi-needs">
          <h2 id="pi-needs">What you need from Campus Insights</h2>
          <ul className="persona__needs">{intro.needs.map((n) => <li key={n}>{n}</li>)}</ul>
        </Card>

        <section aria-labelledby="pi-features">
          <h2 id="pi-features">How Campus Insights meets those needs</h2>
          <ul className="persona__features">
            {intro.features.map((f) => (
              <li key={f.title} className="persona__feature">
                <h3>{f.title}</h3>
                <p>{f.text}</p>
                <p className="persona__where">Find it in: <strong>{f.where}</strong></p>
              </li>
            ))}
          </ul>
        </section>

        {fit && (
          <>
            <Card info labelledBy="pi-fit">
              <h2 id="pi-fit">Why it fits the way you work</h2>
              {fit.messages.map((m) => <blockquote key={m} className="persona__quote">{m}</blockquote>)}
              <ul>{fit.offers.map((o) => <li key={o}>{o}</li>)}</ul>
            </Card>
            <div className="persona__pair">
              <Card labelledBy="pi-commit">
                <h2 id="pi-commit">What it will not do</h2>
                <ul>{fit.commitments.map((c) => <li key={c}>{c}</li>)}</ul>
              </Card>
              <Card labelledBy="pi-start">
                <h2 id="pi-start">A good way to begin</h2>
                <ul>{fit.start.map((c) => <li key={c}>{c}</li>)}</ul>
                {fit.questions.length > 0 && (
                  <>
                    <h3>{fit.questions.length > 1 ? 'Questions worth exploring together' : 'A question worth exploring together'}</h3>
                    <ul>{fit.questions.map((q) => <li key={q}>{q}</li>)}</ul>
                  </>
                )}
              </Card>
            </div>
          </>
        )}

        <Card labelledBy="pi-winston">
          <h2 id="pi-winston">Winston, your guide</h2>
          <ul>{winstonFor(intro.code).map((w) => <li key={w}>{w}</li>)}</ul>
        </Card>

        <Card labelledBy="pi-tools">
          <h2 id="pi-tools">Tools beside the page</h2>
          <ul>{toolsFor(intro.code).map((t) => <li key={t}>{t}</li>)}</ul>
        </Card>

        <div className="persona__go">
          <Button icon={House} onClick={proceed}>Go to my Home</Button>
        </div>
      </div>
    </>
  )
}
