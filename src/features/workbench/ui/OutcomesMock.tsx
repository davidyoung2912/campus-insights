import { Button } from '../../../shared/ui/Button'
import { AlarmClock, CircleCheck, Compass, Plus, SquarePen, TriangleAlert, type LucideIcon } from '../../../shared/ui/icons'
import { OUTCOMES, type OutcomeState } from '../domain/sample'
import { Section } from './parts'

const STATE: Record<OutcomeState, { label: string; icon: LucideIcon; card: string; pill: string }> = {
  flat: { label: 'Not moved', icon: TriangleAlert, card: 'wb-card wb-card--warn', pill: 'wb-pill wb-pill--warning' },
  early: { label: 'Too early', icon: AlarmClock, card: 'wb-card', pill: 'wb-pill' },
  moved: { label: 'Moved', icon: CircleCheck, card: 'wb-card wb-card--good', pill: 'wb-pill wb-pill--success' },
}

export function OutcomesMock() {
  return (
    <>
      <dl className="wb-stats wb-stats--three">
        {(['moved', 'flat', 'early'] as const).map((s) => (
          <div key={s} className="wb-stat"><dt>{STATE[s].label}</dt><dd>{OUTCOMES.filter((o) => o.state === s).length}</dd></div>
        ))}
      </dl>

      <Section title="What was done" count={OUTCOMES.length}>
        {OUTCOMES.map((o) => {
          const { label, icon: Icon, card, pill } = STATE[o.state]
          return (
            <article key={o.action} className={card}>
              <p className={pill}><Icon aria-hidden="true" />{label}</p>
              <h4>{o.action}</h4>
              <p className="wb-meta">{o.when} · {o.who}</p>
              <dl className="wb-change">
                <dt>{o.measure}</dt>
                <dd>Before <strong>{o.before}</strong></dd>
                <dd>Now <strong>{o.since}</strong></dd>
              </dl>
              <p className="wb-meta">{o.note}</p>
              {o.state === 'flat' && (
                <div className="wb-actions">
                  <Button icon={SquarePen} variant="secondary" className="btn--small">Follow up</Button>
                  <Button icon={CircleCheck} variant="secondary" className="btn--small">Close it</Button>
                </div>
              )}
            </article>
          )
        })}
      </Section>

      <p className="wb-unknown">A figure that moved after an action does not show that the action moved it.</p>

      <Button icon={Plus} block>Record another action</Button>
      <Button icon={Compass} variant="secondary" block>Ask Winston what else changed</Button>
    </>
  )
}
