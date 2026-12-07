/* Each row is focusable so its sentence can be read with the keyboard; the row is a focus stop, not a control. */
/* oxlint-disable jsx-a11y/no-noninteractive-tabindex */
import { Link } from 'react-router'
import type { Mark } from '../logic/chartInsight'
import type { ChartSeriesInput } from '../logic/chart'
import { bulletRows } from '../logic/bullet'
import { formatValue, NOT_AVAILABLE } from '../logic/format'
import { safeRoute } from '../logic/widgetModel'
import { useHighlight } from './useHighlight'

/**
 * A bullet chart: for each row the value as a bar, the target as a tick, and three bands around the target (close, near, far) that show distance, not good or bad.
 * The sentence for each row is its accessible name and a visible caption, so the picture adds nothing the text lacks.
 */
export default function BulletChart({ series, unit, marks }: { series: ChartSeriesInput | undefined; unit: string; marks: readonly Mark[] }) {
  const rows = bulletRows(series)
  const h = useHighlight(marks)
  return (
    <div className="bullet">
      <ul className="bullet__list">
        {rows.map((r, i) => {
          const to = safeRoute(r.route)
          const [fl, nl, nh, fh] = r.bands
          return (
            <li key={i} tabIndex={0} aria-label={r.text} className={h.cls('bullet__row', r.label)} style={{ ['--i' as string]: i }} {...h.on(r.label)}>
              <span className="bullet__label">{to ? <Link to={to}>{r.label}</Link> : r.label}</span>
              <svg className="bullet__svg" viewBox="0 0 100 14" preserveAspectRatio="none" aria-hidden="true" focusable="false">
                <rect x="0" y="0" width="100" height="14" className="bullet__band bullet__band--far" />
                {r.bands.length === 4 && (
                  <>
                    <rect x={fl * 100} y="0" width={Math.max(0, (fh - fl) * 100)} height="14" className="bullet__band bullet__band--near" />
                    <rect x={nl * 100} y="0" width={Math.max(0, (nh - nl) * 100)} height="14" className="bullet__band bullet__band--close" />
                  </>
                )}
                {r.value !== null && <rect x="0" y="4.5" width={r.valueAt * 100} height="5" className="bullet__bar" />}
                {r.targetAt !== null && <rect x={r.targetAt * 100 - 0.4} y="1.5" width="0.8" height="11" className="bullet__target" />}
              </svg>
              <span className="bullet__value">{r.value === null ? NOT_AVAILABLE : formatValue(r.value, unit)}{r.target !== null && <span className="muted"> / target {formatValue(r.target, unit)}</span>}</span>
            </li>
          )
        })}
      </ul>
      <p className="muted bullet__key">Bar is the value, the dark tick is the target. Shading shows distance from the target (within 5% and within 15%), not whether a change is good.</p>
    </div>
  )
}
