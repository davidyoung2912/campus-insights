import type { ReactNode } from 'react'
import { DataScopePromo } from '../datascope/DataScopePromo'
import { Card } from '../ui/Card'
import { CircleHelp, CircleUser, Handshake, LayoutGrid, ThumbsUp } from '../ui/icons'
import { PERSONA_TOGETHER } from './collaboration'
import { IntroSections } from './IntroSections'
import { WorkingTogether } from './WorkingTogether'
import { featureGroups, personaFitFor, toolsFor, winstonFor, type PersonaIntro } from './personaIntros'
import welcomeLogo from '../../assets/logos/welcome-logo.webp'

/** The introduction's content for one role, drawn the same on the first-sign-in screen and in the About site's Roles dialog. `action` is the button under the opening text. */
export function PersonaIntroBody({ intro, action }: { intro: PersonaIntro; action?: ReactNode }) {
  const fit = personaFitFor(intro.code)
  const together = PERSONA_TOGETHER[intro.code]
  return (
    <>
      <Card hero>
        <div className="persona__hero">
          <div>
            <h2 id="pi-intro">Welcome to Campus Insights</h2>
            {intro.intro.map((p) => <p key={p}>{p}</p>)}
            <p className="muted">Everything you will see is fictional and synthetic: the properties, universities, people and figures. Nothing describes a real company.</p>
            {action}
          </div>
          <img src={welcomeLogo} alt="" width={200} height={200} className="persona__art" />
        </div>
      </Card>

      {intro.features.some((f) => f.title === 'DataScope') && (
        <DataScopePromo to="/about/datascope" title="New for you: DataScope" action="See what DataScope does"
          text={`Take any figure you work with apart: break it down, compare it, explain it and open the records behind it, under your own access. It is in Home quick tasks, or press Break Down beside a figure.`}
          questions={['Why did this figure change?', 'Which property is out of line?', 'What is behind this number?']} />
      )}

      <IntroSections key={intro.code} sections={[
        { label: 'Your Role', icon: CircleUser, content: (<>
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
        </>) },
        { label: 'What You Get', icon: LayoutGrid, content: (<>
      <section aria-labelledby="pi-features">
        <h2 id="pi-features">How Campus Insights meets those needs</h2>
        {featureGroups(intro.features).map(({ title, features }) => (
          <div key={title}>
            <h3 className="persona__group">{title}</h3>
            <ul className="persona__features">
              {features.map((f) => (
                <li key={f.title} className="persona__feature">
                  <h4>{f.title}</h4>
                  <p>{f.text}</p>
                  <p className="persona__where">Find it in: <strong>{f.where}</strong></p>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </section>
        </>) },
        ...(together ? [{ label: 'Working Together', icon: Handshake, content: <WorkingTogether rows={together} /> }] : []),
        ...(fit ? [{ label: 'How It Fits', icon: ThumbsUp, content: (<>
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
        </>) }] : []),
        { label: 'Help And Tools', icon: CircleHelp, content: (<>
      <Card labelledBy="pi-winston">
        <h2 id="pi-winston">Winston, your guide</h2>
        <ul>{winstonFor(intro.code).map((w) => <li key={w}>{w}</li>)}</ul>
      </Card>

      <Card labelledBy="pi-tools">
        <h2 id="pi-tools">Tools beside the page</h2>
        <ul>{toolsFor(intro.code).map((t) => <li key={t}>{t}</li>)}</ul>
      </Card>
        </>) },
      ]} />
    </>
  )
}
