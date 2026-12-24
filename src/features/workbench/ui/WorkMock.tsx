import { Button } from '../../../shared/ui/Button'
import { AlarmClock, Check, ExternalLink, Lightbulb } from '../../../shared/ui/icons'
import { initials, WORK } from '../domain/sample'
import { Section } from './parts'

export function WorkMock() {
  const { first } = WORK
  return (
    <>
      <dl className="wb-stats">
        {WORK.counts.map((c) => <div key={c.label} className={c.label === 'Overdue' ? 'wb-stat wb-stat--alert' : 'wb-stat'}><dt>{c.label}</dt><dd>{c.value}</dd></div>)}
      </dl>

      <Section title="Start here">
        <article className="wb-card wb-card--lead">
          <p className="wb-pill wb-pill--danger"><AlarmClock aria-hidden="true" />{first.due}</p>
          <h4>{first.title}</h4>
          <p className="wb-meta">{first.where} · from {first.from}</p>
          <p className="wb-why"><Lightbulb aria-hidden="true" />{first.why}</p>
          <div className="wb-actions">
            <Button icon={ExternalLink} className="btn--small">Open</Button>
            <Button icon={Check} variant="secondary" className="btn--small">Complete</Button>
          </div>
        </article>
      </Section>

      <Section title="Also due today" count={WORK.today.length}>
        <ul className="wb-list">
          {WORK.today.map((t) => (
            <li key={t.title} className="wb-row">
              <span className="wb-tick" aria-hidden="true" />
              <span><strong>{t.title}</strong><span className="wb-meta">{t.where}</span></span>
              <span className="wb-pill">{t.tag}</span>
            </li>
          ))}
        </ul>
      </Section>

      <Section title="Waiting on others" count={WORK.waiting.length}>
        <ul className="wb-list">
          {WORK.waiting.map((w) => (
            <li key={w.title} className="wb-row">
              <span className="wb-avatar" aria-hidden="true">{initials(w.who)}</span>
              <span><strong>{w.title}</strong><span className="wb-meta">{w.who}</span></span>
              <span className="wb-pill wb-pill--warning">{w.age}</span>
            </li>
          ))}
        </ul>
      </Section>

      <Section title="Week ahead">
        <ol className="wb-week">
          {WORK.week.map((d) => <li key={d.day}><span className="wb-week__day">{d.day}</span><ul>{d.items.map((i) => <li key={i}>{i}</li>)}</ul></li>)}
        </ol>
      </Section>
    </>
  )
}
