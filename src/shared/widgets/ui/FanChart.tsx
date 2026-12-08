import { useId, useState } from 'react'
import { fan, type FanPoint } from '../logic/fan'
import type { Box } from '../logic/chart'

const BOX: Box = { width: 640, height: 260, left: 52, right: 16, top: 14, bottom: 34 }

/**
 * A forecast with its range as a band. Point at or focus a dot to read it; the whole series is also written out as text for screen readers and a table elsewhere on the page.
 * The band is the range the server returned for each point; the chart does not widen it or add to it.
 */
export function FanChart({ title, points, unit, anchor, caption }: { title: string; points: readonly FanPoint[]; unit: string; anchor?: { label: string; value: number }; caption?: string }) {
  const f = fan(points, unit, BOX, anchor)
  const [on, setOn] = useState<number | null>(null)
  const id = useId()
  if (!f) return null
  const stride = Math.max(1, Math.ceil(f.labels.length / 8))
  return (
    <figure className="fan" aria-labelledby={`${id}-t`}>
      <figcaption id={`${id}-t`} className="visually-hidden">{title}. {f.text}</figcaption>
      <svg viewBox={`0 0 ${BOX.width} ${BOX.height}`} className="fan__svg" role="group" aria-label={`${title}: one dot for each point`}>
        {/* Only the drawing is hidden: the dots take focus, so nothing above them may be. */}
        <g aria-hidden="true">
          {f.ticks.map((t) => <g key={t.y}><line x1={BOX.left} x2={BOX.width - BOX.right} y1={t.y} y2={t.y} className="chart__grid" /><text x={BOX.left - 6} y={t.y} textAnchor="end" dominantBaseline="middle" className="chart__tick">{t.text}</text></g>)}
          {f.labels.map((l, i) => i % stride === 0 && <text key={i} x={l.x} y={BOX.height - BOX.bottom + 16} textAnchor="middle" className="chart__tick">{l.text}</text>)}
          {f.band && <path d={f.band} className="fan__band" />}
          <path d={f.line} className="fan__line" fill="none" />
        </g>
        {f.dots.map((d, i) => (
          <circle key={i} cx={d.x} cy={d.y} r={on === i ? 7 : 4.5} className={`fan__dot${d.ranged ? '' : ' fan__dot--actual'}`} tabIndex={0} role="img" aria-label={d.text}
            onPointerEnter={(e) => { if (e.pointerType === 'mouse') setOn(i) }} onPointerLeave={(e) => { if (e.pointerType === 'mouse') setOn(null) }} onFocus={() => setOn(i)} onBlur={() => setOn(null)} onClick={() => setOn(on === i ? null : i)} />
        ))}
      </svg>
      <p className="fan__read" aria-live="polite">{on !== null ? f.dots[on].text : (caption ?? 'Point at or focus a dot to read its value and range.')}</p>
      <p className="muted fan__key"><span className="fan__swatch" aria-hidden="true" /> Shaded band is the forecast range. {anchor ? 'The hollow dot is the latest actual.' : ''}</p>
    </figure>
  )
}
