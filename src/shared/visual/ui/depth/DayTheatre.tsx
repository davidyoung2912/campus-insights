import { groupBy, packLanes, percent } from '../../logic/layout'
import { glyph, type RenderProps } from '../context'

const HOUR = 60
const DEFAULT_LENGTH = 45

const hourText = (m: number) => `${((Math.floor(m / HOUR) + 11) % 12) + 1} ${m < 12 * HOUR ? 'am' : 'pm'}`

/** Hour lanes with cards at their times. The now line is drawn only when the server sends the time (the picture's `limit`, in minutes). */
export default function DayTheatre({ ctx }: RenderProps) {
  const { data } = ctx
  const timed = data.marks.filter((m) => m.start !== undefined)
  const min = Math.floor(Math.min(...timed.map((m) => m.start!), data.limit ?? Infinity) / HOUR) * HOUR
  const max = Math.ceil(Math.max(...timed.map((m) => m.finish ?? m.start! + DEFAULT_LENGTH), data.limit ?? -Infinity) / HOUR) * HOUR
  const length = max - min || HOUR
  const hours = timed.length > 0 ? Array.from({ length: length / HOUR + 1 }, (_, i) => min + i * HOUR) : []
  return (
    <div className="vis-scroll">
      <div className="vis-day">
        {hours.length > 0 && <div className="vis-day__hours" aria-hidden="true">{hours.slice(0, -1).map((h) => <span key={h} style={{ left: percent((h - min) / length) }}>{hourText(h)}</span>)}</div>}
        {groupBy(data.marks, (m) => m.lane ?? '').map(([lane, marks]) => {
          const inTime = marks.filter((m) => m.start !== undefined)
          const rows = packLanes(inTime.map((m) => ({ from: m.start!, to: m.finish ?? m.start! + DEFAULT_LENGTH })))
          return (
            <div key={lane} className="vis-day__lane" role="group" aria-label={lane || data.title}>
              <span className="vis-lanes__name">{lane}</span>
              <div className="vis-day__track" style={{ ['--rows' as string]: Math.max(1, ...rows.map((r) => r + 1)) }}>
                {ctx.showToday && data.limit !== undefined && <span className="vis-day__now" style={{ left: percent((data.limit - min) / length) }} aria-hidden="true" />}
                {inTime.map((m, i) => (
                  <button key={m.id} type="button" style={{ left: percent((m.start! - min) / length), width: percent(((m.finish ?? m.start! + DEFAULT_LENGTH) - m.start!) / length), ['--row' as string]: rows[i] }} {...ctx.props(m, 'vis-day__card')}>
                    <span aria-hidden="true">{glyph(m)}</span> {m.time} {m.label}
                  </button>
                ))}
              </div>
              {marks.filter((m) => m.start === undefined).map((m) => <button key={m.id} type="button" {...ctx.props(m, 'vis-chip')}>{glyph(m)} {m.label}</button>)}
            </div>
          )
        })}
      </div>
    </div>
  )
}
