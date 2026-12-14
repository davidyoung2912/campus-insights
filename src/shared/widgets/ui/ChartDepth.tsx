import { useId, useState } from 'react'
import { CircleCheck, Minus, Radar } from '../../ui/icons'
import { chartDepth } from '../logic/chartDepth'

/**
 * A small mark in the chart's header for a chart with logic behind it (Phase 27 C11): watched by a Mycroft monitor, next steps from playbooks, an outcome check. It opens a three-line note;
 * Escape closes it. A chart that follows nothing shows no mark, so the mark is a promise the chart keeps.
 */
export function ChartDepth({ metricCode }: { metricCode?: string | null }) {
  const [open, setOpen] = useState(false)
  const id = useId()
  const d = chartDepth(metricCode)
  if (!d) return null
  return (
    <span className="chart-depth">
      <button type="button" className="helptip__btn chart-depth__btn" aria-expanded={open} aria-controls={id} aria-label={d.summary} title={d.summary} onClick={() => setOpen((o) => !o)} onKeyDown={(e) => { if (e.key === 'Escape') setOpen(false) }}>
        <Radar aria-hidden="true" />
      </button>
      {open && (
        <span id={id} className="chart-depth__note" role="note">
          <strong>Decision chart</strong>
          <ul className="plain-list">
            {d.rows.map((r) => (
              <li key={r.key} className={r.yes ? '' : 'muted'}>
                {r.yes ? <CircleCheck aria-hidden="true" focusable="false" className="btn__icon" /> : <Minus aria-hidden="true" focusable="false" className="btn__icon" />} {r.text}
              </li>
            ))}
          </ul>
          <span className="muted">Suggestions, not findings about cause.</span>
        </span>
      )}
    </span>
  )
}
