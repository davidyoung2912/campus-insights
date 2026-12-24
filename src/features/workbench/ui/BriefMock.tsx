import { Button } from '../../../shared/ui/Button'
import { Compass, Copy, Printer } from '../../../shared/ui/icons'
import { BRIEF } from '../domain/sample'
import { Section } from './parts'

export function BriefMock() {
  return (
    <>
      <article className="wb-card wb-card--lead">
        <p className="wb-pill">{BRIEF.meeting}</p>
        <h4>In three lines</h4>
        <ol className="wb-lines">{BRIEF.summary.map((s) => <li key={s}>{s}</li>)}</ol>
      </article>

      <Section title="Talking points">
        <ul className="wb-points">{BRIEF.points.map((p) => <li key={p}>{p}</li>)}</ul>
      </Section>

      <Section title="You are likely to be asked" count={BRIEF.questions.length}>
        {BRIEF.questions.map((x) => (
          <article key={x.q} className="wb-card">
            <h4>{x.q}</h4>
            <p>{x.a}</p>
            <p className="wb-meta">Source: {x.source}</p>
          </article>
        ))}
      </Section>

      <Section title="Open decisions" count={BRIEF.decisions.length}>
        <ul className="wb-list">
          {BRIEF.decisions.map((d) => (
            <li key={d} className="wb-row"><span className="wb-tick" aria-hidden="true" /><span>{d}</span></li>
          ))}
        </ul>
      </Section>

      <div className="wb-actions">
        <Button icon={Copy} className="btn--small">Copy</Button>
        <Button icon={Printer} variant="secondary" className="btn--small">Print</Button>
      </div>
      <Button icon={Compass} variant="secondary" block>Ask Winston to tighten this</Button>
    </>
  )
}
