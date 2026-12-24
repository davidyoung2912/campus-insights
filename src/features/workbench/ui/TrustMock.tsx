import { Button } from '../../../shared/ui/Button'
import { AlarmClock, CircleCheck, Compass, Send, TriangleAlert } from '../../../shared/ui/icons'
import { TRUST } from '../domain/sample'
import { Section } from './parts'

export function TrustMock() {
  return (
    <>
      <article className="wb-card wb-card--warn">
        <p className="wb-pill wb-pill--warning"><TriangleAlert aria-hidden="true" />Use with care</p>
        <h4>{TRUST.verdict}</h4>
        <p className="wb-meta">{TRUST.why}</p>
      </article>

      <Section title="Last updated">
        <ul className="wb-list">
          {TRUST.fresh.map((f) => {
            const Icon = f.provisional ? AlarmClock : CircleCheck
            return (
              <li key={f.figure} className="wb-row">
                <Icon aria-hidden="true" />
                <span><strong>{f.figure}</strong><span className="wb-meta">{f.when}</span></span>
                <span className={f.provisional ? 'wb-pill wb-pill--warning' : 'wb-pill wb-pill--success'}>{f.provisional ? 'Provisional' : 'Current'}</span>
              </li>
            )
          })}
        </ul>
      </Section>

      <Section title="Still missing" count={TRUST.missing.length}>
        <ul className="wb-list">
          {TRUST.missing.map((m) => (
            <li key={m.name} className="wb-row">
              <span className="wb-dot" aria-hidden="true" />
              <span><strong>{m.name}</strong><span className="wb-meta">{m.note}</span></span>
            </li>
          ))}
        </ul>
      </Section>

      <Section title="How it is defined">
        <dl className="wb-terms">
          {TRUST.definitions.map((d) => <div key={d.term}><dt>{d.term}</dt><dd>{d.meaning}</dd></div>)}
        </dl>
      </Section>

      <Section title="Not recorded">
        <p className="wb-unknown">{TRUST.unrecorded}</p>
      </Section>

      <Button icon={Send} block>Chase the missing invoice</Button>
      <Button icon={Compass} variant="secondary" block>Ask Winston how NOI is worked out</Button>
    </>
  )
}
