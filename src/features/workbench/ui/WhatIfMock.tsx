import { Button } from '../../../shared/ui/Button'
import { Compass, Save, SlidersHorizontal } from '../../../shared/ui/icons'
import { WHAT_IF } from '../domain/sample'
import { Section } from './parts'

export function WhatIfMock() {
  const rows = [{ label: 'As things are', gap: WHAT_IF.base }, ...WHAT_IF.scenarios.map((s) => ({ label: s.name, gap: s.gap }))]
  return (
    <>
      <article className="wb-card wb-card--risk">
        <h4>Gap against budget over a year</h4>
        <p className="wb-figure"><strong>${WHAT_IF.base}K</strong><span>short, if nothing changes</span></p>
      </article>

      <Section title="Gap left, by scenario">
        <ul className="wb-bars wb-bars--compare">
          {rows.map((r, i) => (
            <li key={r.label}>
              <span>{r.label}</span>
              <span className={i === 0 ? 'wb-bar wb-bar--own' : 'wb-bar'} aria-hidden="true"><span style={{ width: `${(r.gap / WHAT_IF.base) * 100}%` }} /></span>
              <span>${r.gap}K</span>
            </li>
          ))}
        </ul>
      </Section>

      <Section title="What each one changes" count={WHAT_IF.scenarios.length}>
        <ul className="wb-list">
          {WHAT_IF.scenarios.map((s) => (
            <li key={s.name} className="wb-row">
              <span className="wb-dot" aria-hidden="true" />
              <span><strong>{s.name}</strong><span className="wb-meta">{s.change}</span></span>
              <span className="wb-pill">${WHAT_IF.base - s.gap}K less</span>
            </li>
          ))}
        </ul>
      </Section>

      <Section title="Assumed">
        <ul className="wb-points">
          {WHAT_IF.assumptions.map((a) => <li key={a}>{a}</li>)}
        </ul>
      </Section>
      <p className="wb-unknown">These are sums on the assumptions above, not a forecast.</p>

      <Button icon={SlidersHorizontal} block>Try another change</Button>
      <Button icon={Save} variant="secondary" block>Save this comparison</Button>
      <Button icon={Compass} variant="secondary" block>Ask Winston about the assumptions</Button>
    </>
  )
}
