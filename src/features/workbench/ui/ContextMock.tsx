import { Button } from '../../../shared/ui/Button'
import { Building2, Compass } from '../../../shared/ui/icons'
import { CONTEXT, PLACE } from '../domain/sample'
import { Section } from './parts'

function Spark({ values }: { values: readonly number[] }) {
  const low = Math.min(...values)
  const span = Math.max(...values) - low || 1
  const points = values.map((v, i) => `${(i / (values.length - 1)) * 100},${22 - ((v - low) / span) * 20}`)
  return (
    <svg className="wb-spark" viewBox="0 0 100 24" preserveAspectRatio="none" aria-hidden="true">
      <polyline points={points.join(' ')} />
    </svg>
  )
}

export function ContextMock() {
  return (
    <>
      <article className="wb-card wb-card--lead">
        <h4><Building2 aria-hidden="true" />{PLACE} <span className="wb-pill">{CONTEXT.code}</span></h4>
        <p className="wb-meta">{CONTEXT.about}</p>
        <p className="wb-pill wb-pill--warning">{CONTEXT.status}</p>
      </article>

      <dl className="wb-figures">
        {CONTEXT.figures.map((f) => (
          <div key={f.label} className={f.risk ? 'wb-card wb-kpi wb-kpi--risk' : 'wb-card wb-kpi'}>
            <dt>{f.label}</dt>
            <dd><strong>{f.value}</strong><span className="wb-meta">{f.note}</span><Spark values={f.trend} /></dd>
          </div>
        ))}
      </dl>

      <Section title="Related apps">
        <ul className="wb-list">
          {CONTEXT.related.map((r) => (
            <li key={r.app} className="wb-row">
              <span className="wb-dot" aria-hidden="true" />
              <span><strong>{r.app}</strong><span className="wb-meta">{r.note}</span></span>
            </li>
          ))}
        </ul>
      </Section>

      <Section title="People">
        <ul className="wb-list">
          {CONTEXT.people.map((p) => (
            <li key={p.name} className="wb-row">
              <span className="wb-avatar" aria-hidden="true">{p.name.split(' ').map((n) => n[0]).join('')}</span>
              <span><strong>{p.name}</strong><span className="wb-meta">{p.role}</span></span>
            </li>
          ))}
        </ul>
      </Section>

      <Section title="Recent activity">
        <ol className="wb-week">
          {CONTEXT.activity.map((a) => <li key={a.what}><span className="wb-week__day">{a.when}</span><p className="wb-meta">{a.what}</p></li>)}
        </ol>
      </Section>

      <Button icon={Compass} variant="secondary" block>Ask Winston about this property</Button>
    </>
  )
}
