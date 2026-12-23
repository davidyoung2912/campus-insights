import { dayNumber } from '../../logic/dates'
import { dayText, stateWords } from '../../logic/model'
import { arcPath, dialAngle, onCircle } from '../../logic/layout'
import { glyph, type RenderProps } from '../context'
import type { Mark } from '../../logic/model'

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
const DAY_MINUTES = 1440

/** Where a date sits round the year, 0 at 1 January. */
const ofYear = (iso: string | undefined): number => {
  const d = dayNumber(iso)
  const first = dayNumber(`${iso?.slice(0, 4)}-01-01`)
  return d === null || first === null ? 0 : (d - first) / 365
}

/** A 24-hour ring (marks with minutes) or a 12-month ring (marks with dates), with arcs and markers. */
export default function Dial({ ctx }: RenderProps) {
  const { data } = ctx
  const clock = data.marks.some((m) => m.start !== undefined)
  const span = (m: Mark): [number, number] => {
    const from = clock ? (m.start ?? 0) / DAY_MINUTES : ofYear(m.date)
    let to = clock ? (m.finish ?? m.start ?? 0) / DAY_MINUTES : ofYear(m.end ?? m.date)
    // A window past midnight or the new year wraps round.
    if (to < from) to += 1
    return [dialAngle(from), dialAngle(to)]
  }
  const ticks = clock ? [0, 6, 12, 18].map((h) => ({ at: h / 24, text: `${h}:00` })) : MONTHS.map((text, i) => ({ at: i / 12, text }))
  return (
    <div className="vis-dial">
      <svg viewBox="0 0 220 220" className="vis-svg vis-dial__svg" role="group" aria-label={data.title}>
        <circle cx="110" cy="110" r="72" className="vis-ring__rest" />
        {ticks.map((t) => { const p = onCircle(110, 110, 100, dialAngle(t.at + (clock ? 0 : 1 / 24))); return <text key={t.text} x={p.x} y={p.y + 4} textAnchor="middle" className="vis-small" aria-hidden="true">{t.text}</text> })}
        {!clock && ctx.showToday && data.today && <path d={`M 110 110 L ${onCircle(110, 110, 86, dialAngle(ofYear(data.today))).x} ${onCircle(110, 110, 86, dialAngle(ofYear(data.today))).y}`} className="vis-today" aria-hidden="true" />}
        {data.marks.map((m) => {
          const [from, to] = span(m)
          const end = onCircle(110, 110, 72, from)
          return (
            <g key={m.id} role="button" {...ctx.props(m, 'vis-arc')}>
              {to - from > 2 ? <path d={arcPath(110, 110, 72, from, to)} className="vis-arc__line" /> : <circle cx={end.x} cy={end.y} r="10" className="vis-fill" />}
              <text x={onCircle(110, 110, 72, (from + to) / 2).x} y={onCircle(110, 110, 72, (from + to) / 2).y + 4} textAnchor="middle" className="vis-dot__glyph" aria-hidden="true">{glyph(m)}</text>
            </g>
          )
        })}
      </svg>
      <ul className="vis-dial__key" aria-hidden="true">
        {data.marks.map((m) => <li key={m.id}>{glyph(m)} {m.label} {m.time ?? (m.date ? dayText(m.date) : '')} {stateWords(m)}</li>)}
      </ul>
    </div>
  )
}
