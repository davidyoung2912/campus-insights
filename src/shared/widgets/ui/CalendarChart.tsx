import { useState } from 'react'
import type { Mark } from '../logic/chartInsight'
import type { ChartSeriesInput } from '../logic/chart'
import { calendar, WEEKDAYS } from '../logic/calendar'
import { formatValue } from '../logic/format'

const CELL = 18
const GAP = 3
const LEFT = 34
const TOP = 20

/** A calendar heat map: a cell per day, five levels of one colour with the lowest and highest values written in the key. A day with no value is an empty outline; pointing at, focusing or tapping a day reads it out. */
export default function CalendarChart({ series, marks }: { series: ChartSeriesInput | undefined; marks: readonly Mark[] }) {
  const c = calendar(series)
  const [on, setOn] = useState<string | null>(null)
  if (!c) return <p className="muted">There are not enough days to draw a calendar.</p>
  const width = LEFT + c.weeks * (CELL + GAP)
  const height = TOP + 7 * (CELL + GAP)
  const shown = c.cells.find((x) => x.date === on)
  return (
    <div className="calendar">
      <div className="table-wrap">
        <svg viewBox={`0 0 ${width} ${height}`} className="calendar__svg" style={{ minWidth: `${Math.min(width, 640)}px` }} role="group" aria-label={`${c.name} by day, ${c.cells.length} days; use the table below for every value`}>
          {c.months.map((m) => <text key={`${m.label}${m.col}`} x={LEFT + m.col * (CELL + GAP)} y={12} className="calendar__label">{m.label}</text>)}
          {WEEKDAYS.map((d, i) => i % 2 === 0 && <text key={d} x={LEFT - 6} y={TOP + i * (CELL + GAP) + CELL * 0.7} textAnchor="end" className="calendar__label">{d}</text>)}
          {c.cells.map((x) => {
            const spot = marks.length > 0 && marks.some((m) => m.label === x.date || m.label === undefined)
            return (
              <rect key={x.date} x={LEFT + x.col * (CELL + GAP)} y={TOP + x.row * (CELL + GAP)} width={CELL} height={CELL} rx="3" tabIndex={0} role="img" aria-label={x.text}
                className={`calendar__cell calendar__cell--${x.level ?? 'na'}${on === x.date ? ' is-hot' : ''}${spot ? ' is-spot' : ''}`}
                onPointerEnter={(e) => { if (e.pointerType === 'mouse') setOn(x.date) }} onPointerLeave={(e) => { if (e.pointerType === 'mouse') setOn(null) }}
                onFocus={() => setOn(x.date)} onBlur={() => setOn(null)} onClick={() => setOn(on === x.date ? null : x.date)} />
            )
          })}
        </svg>
      </div>
      <p className="calendar__read" aria-live="polite">{shown ? shown.text : 'Point at, focus or tap a day to read it.'}</p>
      <p className="calendar__scale muted" aria-hidden="true">Lower {formatValue(c.min, c.unit)} <span className="calendar__swatch calendar__cell--1" /><span className="calendar__swatch calendar__cell--2" /><span className="calendar__swatch calendar__cell--3" /><span className="calendar__swatch calendar__cell--4" /> {formatValue(c.max, c.unit)} higher</p>
    </div>
  )
}
