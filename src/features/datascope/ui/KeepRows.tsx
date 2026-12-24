import { useState } from 'react'
import { Button } from '../../../shared/ui/Button'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Funnel, X } from '../../../shared/ui/icons'
import { keepText } from '../logic/result'
import { canKeep, MAX_KEEPS, setKeep, type Analysis } from '../logic/spec'
import type { Dataset } from '../logic/types'

/** Keeps the rows whose figure is within limits. The rest are added together as Other, so the totals do not change. */
export function KeepRows({ d, a, change }: { d: Dataset; a: Analysis; change: (next: Analysis) => void }) {
  const [picked, setPicked] = useState('')
  const [low, setLow] = useState('')
  const [high, setHigh] = useState('')
  if (!canKeep(d, a)) return null
  const chosen = d.measures.filter((m) => a.measures.includes(m.code))
  const figure = chosen.find((m) => m.code === picked) ?? chosen[0]
  if (!figure) return null
  // A percentage is typed as one and sent as a ratio.
  const percent = figure.unit === 'PERCENT'
  const amount = (v: string) => (v.trim() === '' || !Number.isFinite(Number(v)) ? undefined : percent ? Number(v) / 100 : Number(v))
  const min = amount(low), max = amount(high)
  const backwards = min !== undefined && max !== undefined && min > max
  const full = (a.keep?.length ?? 0) >= MAX_KEEPS && !a.keep?.some((k) => k.measure === figure.code)
  const apply = () => { change(setKeep(a, figure.code, min, max)); setLow(''); setHigh('') }
  return (
    <section className="ds-zone" aria-label="Keep rows by figure">
      <h3>Keep rows by figure</h3>
      <ul className="plain ds-chips">
        {a.keep?.map((k) => (
          <li key={k.measure}>
            <button type="button" className="chip" aria-label={`Clear: ${keepText(d, k)}`} onClick={() => change(setKeep(a, k.measure))}><X aria-hidden="true" focusable="false" className="btn__icon" />{keepText(d, k)}</button>
          </li>
        ))}
      </ul>
      <SelectField label="Figure" value={figure.code} options={chosen.map((m) => ({ value: m.code, label: m.label }))} onChange={setPicked} />
      <Field label={percent ? 'At least (%)' : 'At least'} type="number" inputMode="decimal" value={low} onChange={(e) => setLow(e.target.value)} />
      <Field label={percent ? 'At most (%)' : 'At most'} type="number" inputMode="decimal" value={high} onChange={(e) => setHigh(e.target.value)} />
      {backwards && <p className="muted" role="alert">The lowest value is above the highest.</p>}
      {full && <p className="muted">At most {MAX_KEEPS} figures can be used.</p>}
      <Button icon={Funnel} variant="secondary" disabled={full || backwards || (min === undefined && max === undefined)} onClick={apply}>Keep these rows</Button>
      <p className="muted">Applies to the first row field. The rest are added together as Other.</p>
    </section>
  )
}
