import { Button } from '../../../shared/ui/Button'
import { AlarmClock, CircleCheck, Compass, Pencil, Plus, TriangleAlert, type LucideIcon } from '../../../shared/ui/icons'
import { WATCH, type WatchState } from '../domain/sample'
import { Section } from './parts'

const STATE: Record<WatchState, { label: string; icon: LucideIcon; card: string; pill: string }> = {
  passed: { label: 'Limit passed', icon: TriangleAlert, card: 'wb-card wb-card--risk', pill: 'wb-pill wb-pill--danger' },
  close: { label: 'Getting close', icon: AlarmClock, card: 'wb-card wb-card--warn', pill: 'wb-pill wb-pill--warning' },
  within: { label: 'Within limit', icon: CircleCheck, card: 'wb-card wb-card--good', pill: 'wb-pill wb-pill--success' },
}

/** The trend, with the limit as a dashed line across it. */
function Against({ values, limit, state }: { values: readonly number[]; limit: number; state: WatchState }) {
  const low = Math.min(...values, limit)
  const span = Math.max(...values, limit) - low || 1
  const y = (v: number) => 30 - ((v - low) / span) * 28
  return (
    <svg className={`wb-against wb-against--${state}`} viewBox="0 0 100 32" preserveAspectRatio="none" aria-hidden="true">
      <line x1="0" x2="100" y1={y(limit)} y2={y(limit)} />
      <polyline points={values.map((v, i) => `${(i / (values.length - 1)) * 100},${y(v)}`).join(' ')} />
    </svg>
  )
}

export function WatchMock() {
  return (
    <>
      <dl className="wb-stats wb-stats--three">
        {(['passed', 'close', 'within'] as const).map((s) => (
          <div key={s} className={s === 'passed' ? 'wb-stat wb-stat--alert' : 'wb-stat'}><dt>{STATE[s].label}</dt><dd>{WATCH.items.filter((i) => i.state === s).length}</dd></div>
        ))}
      </dl>

      <Section title="Your limits" count={WATCH.items.length}>
        {WATCH.items.map((w) => {
          const { label, icon: Icon, card, pill } = STATE[w.state]
          return (
            <article key={w.name} className={card}>
              <p className={pill}><Icon aria-hidden="true" />{label}</p>
              <h4>{w.name}</h4>
              <p className="wb-figure wb-figure--plain"><strong>{w.now}</strong><span>{w.limit}</span></p>
              <Against values={w.trend} limit={w.at} state={w.state} />
              <p className="wb-meta">{w.note}</p>
              {w.state === 'passed' && (
                <div className="wb-actions">
                  <Button icon={Pencil} variant="secondary" className="btn--small">Change limit</Button>
                </div>
              )}
            </article>
          )
        })}
      </Section>

      <Section title="Waiting for" count={WATCH.waiting.length}>
        <ul className="wb-list">
          {WATCH.waiting.map((w) => (
            <li key={w.name} className="wb-row">
              <span className="wb-dot" aria-hidden="true" />
              <span><strong>{w.name}</strong><span className="wb-meta">{w.note}</span></span>
            </li>
          ))}
        </ul>
      </Section>

      <Button icon={Plus} block>Watch something else</Button>
      <Button icon={Compass} variant="secondary" block>Ask Winston what moved</Button>
    </>
  )
}
