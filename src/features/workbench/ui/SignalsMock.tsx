import { Button } from '../../../shared/ui/Button'
import { Compass, Search, TrendingUp, TriangleAlert, UserPlus } from '../../../shared/ui/icons'
import { SIGNALS } from '../domain/sample'
import { Section } from './parts'

/** The priority finding's trend: a line with a soft fill, budget as the top edge. */
function Trend({ values }: { values: readonly number[] }) {
  const low = Math.min(...values)
  const points = values.map((v, i) => `${(i / (values.length - 1)) * 300},${6 + (v / low) * 48}`)
  return (
    <svg className="wb-trend" viewBox="0 0 300 60" preserveAspectRatio="none" role="img" aria-label={`Gap to budget widened from ${Math.abs(values[0]!)} to ${Math.abs(low)} percent over ${values.length} months`}>
      <line x1="0" x2="300" y1="6" y2="6" className="wb-trend__plan" />
      <polygon points={`0,6 ${points.join(' ')} 300,6`} className="wb-trend__area" />
      <polyline points={points.join(' ')} className="wb-trend__line" />
    </svg>
  )
}

export function SignalsMock() {
  const p = SIGNALS.priority
  return (
    <>
      <Section title="Needs attention">
        <article className="wb-card wb-card--risk">
          <p className="wb-pill wb-pill--danger"><TriangleAlert aria-hidden="true" />Risk · {p.when}</p>
          <h4>{p.title}</h4>
          <p className="wb-figure"><strong>{p.figure}</strong><span>{p.figureNote}</span></p>
          <Trend values={p.trend} />
          <p>{p.matters}</p>
          <h5>Share of the cost gap</h5>
          <ul className="wb-bars">
            {p.drivers.map((d) => (
              <li key={d.label}>
                <span>{d.label} <span className="wb-meta">{d.change}</span></span>
                <span className="wb-bar" aria-hidden="true"><span style={{ width: `${d.share}%` }} /></span>
                <span>{d.share}%</span>
              </li>
            ))}
          </ul>
          <p className="wb-unknown"><strong>Not yet known.</strong> {p.unknown}</p>
          <div className="wb-actions">
            <Button icon={Search} className="btn--small">Investigate</Button>
            <Button icon={UserPlus} variant="secondary" className="btn--small">Assign</Button>
          </div>
        </article>
      </Section>

      <Section title="Opportunities" count={SIGNALS.opportunities.length}>
        {SIGNALS.opportunities.map((o) => (
          <article key={o.title} className="wb-card wb-card--good">
            <h4><TrendingUp aria-hidden="true" />{o.title}</h4>
            <p className="wb-meta">{o.where} · {o.note}</p>
          </article>
        ))}
      </Section>

      <Section title="Watching" count={SIGNALS.watching.length}>
        <ul className="wb-list">
          {SIGNALS.watching.map((w) => (
            <li key={w.title} className="wb-row">
              <span className="wb-dot" aria-hidden="true" />
              <span><strong>{w.title}</strong><span className="wb-meta">{w.note}</span></span>
              <span className="wb-pill wb-pill--warning">{w.level}</span>
            </li>
          ))}
        </ul>
      </Section>

      <Button icon={Compass} variant="secondary" block>Ask Winston about these</Button>
    </>
  )
}
