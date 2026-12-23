import { useState } from 'react'
import { Button } from '../../ui/Button'
import { CalendarDays, CalendarRange } from '../../ui/icons'
import { covers, dateAxis, monthGrid, monthText, partialGrid } from '../logic/dates'
import { dayText, valueWords, stateWords, type Mark } from '../logic/model'
import { packLanes, percent, groupBy } from '../logic/layout'
import { glyph, type RenderProps } from './context'

/** A vertical list of dated events. */
export function Timeline({ ctx }: RenderProps) {
  const marks = [...ctx.data.marks].sort((a, b) => (a.date ?? '').localeCompare(b.date ?? ''))
  return (
    <ol className="vis-timeline">
      {marks.map((m) => (
        <li key={m.id}>
          <button type="button" {...ctx.props(m, 'vis-timeline__item')}>
            <span className="vis-timeline__icon" aria-hidden="true">{glyph(m)}</span>
            <span className="vis-timeline__date">{m.date ? dayText(m.date) : ''} {m.time}</span>
            <span className="vis-timeline__label">{m.label}</span>
            <span className="vis-timeline__state">{[stateWords(m), valueWords(m)].filter(Boolean).join(' ')}</span>
          </button>
        </li>
      ))}
    </ol>
  )
}

/** The width a rail label takes, as a share of the rail: marks closer than this go on another row, so none overlap. */
const RAIL_LABEL = 0.22

/** A horizontal line with a today marker and dated marks. */
export function Rail({ ctx }: RenderProps) {
  const { data } = ctx
  const axis = dateAxis([...data.marks.map((m) => m.date), ctx.showToday ? data.today : undefined])
  if (!axis) return null
  const placed = data.marks.flatMap((m) => { const at = axis.at(m.date); return at === null ? [] : [{ m, at }] })
  const rows = packLanes(placed.map((p) => ({ from: Math.round(p.at * 1000), to: Math.round((p.at + RAIL_LABEL) * 1000) })))
  const today = ctx.showToday ? axis.at(data.today) : null
  return (
    <div className="vis-rail" style={{ ['--rows' as string]: Math.max(1, ...rows.map((r) => r + 1)) }}>
      <div className="vis-rail__line" aria-hidden="true" />
      {today !== null && <div className="vis-rail__today" style={{ left: percent(today) }} aria-hidden="true"><span>Today</span></div>}
      {placed.map(({ m, at }, i) => (
        <button key={m.id} type="button" style={{ left: percent(at), ['--row' as string]: rows[i] }} {...ctx.props(m, `vis-rail__mark${at > 0.6 ? ' vis-rail__mark--end' : ''}`)}>
          <span aria-hidden="true">{glyph(m) || '■'}</span> <span className="vis-rail__label">{m.label}</span>
          <span className="vis-rail__date">{dayText(m.date!)}</span>
        </button>
      ))}
    </div>
  )
}

/** One or more periods against today, stacked. */
export function Span({ ctx }: RenderProps) {
  const { data } = ctx
  const axis = dateAxis([...data.marks.flatMap((m) => [m.date, m.end]), ctx.showToday ? data.today : undefined])
  if (!axis) return null
  const today = ctx.showToday ? axis.at(data.today) : null
  return (
    <ul className="vis-span">
      {data.marks.map((m) => {
        const from = axis.at(m.date) ?? 0
        const to = axis.at(m.end ?? m.date) ?? from
        return (
          <li key={m.id} className="vis-span__row">
            <span className="vis-span__label">{m.label}</span>
            <span className="vis-span__track">
              {today !== null && <span className="vis-span__today" style={{ left: percent(today) }} aria-hidden="true" />}
              <button type="button" style={{ left: percent(from), width: percent(Math.max(0.02, to - from)) }} {...ctx.props(m, 'vis-span__bar')} />
            </span>
            <span className="vis-span__dates">{m.date ? dayText(m.date) : ''}{m.end ? ` to ${dayText(m.end)}` : ''}</span>
          </li>
        )
      })}
      {today !== null && <li className="vis-span__key">The upright line is today, {dayText(data.today!)}.</li>}
    </ul>
  )
}

const WEEKDAYS = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun']

/** A partial calendar (the weeks around today) that expands to the month. A day with items is a mark listing them. */
export function Calendar({ ctx }: RenderProps) {
  const { data } = ctx
  const first = data.marks.find((m) => m.date)?.date
  // The weeks around today, unless nothing falls in them: then the month of what there is.
  const [month, setMonth] = useState(() => !data.today || !partialGrid(data.today).flat().some((iso) => data.marks.some((m) => covers(m, iso))))
  const inThisMonth = data.today && data.marks.some((m) => m.date?.slice(0, 7) === data.today!.slice(0, 7))
  const anchor = month ? (inThisMonth ? data.today : first ?? data.today) : data.today
  if (!anchor) return null
  const grid = month ? monthGrid(anchor) : partialGrid(anchor)
  const dayMark = (iso: string, items: readonly Mark[]): Mark => items.length === 1
    ? items[0]!
    : { id: `day:${iso}`, label: dayText(iso), date: iso, detail: items.map((m) => [m.label, m.time, stateWords(m)].filter(Boolean).join(', ')), state: items.find((m) => m.state === 'bad' || m.state === 'watch')?.state ?? items[0]!.state }
  return (
    <div className="vis-cal">
      {month && <p className="vis-cal__month">{monthText(anchor)}</p>}
      <table>
        <caption className="visually-hidden">{data.title}</caption>
        <thead><tr>{WEEKDAYS.map((d) => <th key={d} scope="col">{d}</th>)}</tr></thead>
        <tbody>
          {grid.map((week) => (
            <tr key={week[0]}>
              {week.map((iso) => {
                const items = data.marks.filter((m) => covers(m, iso))
                const outside = month && iso.slice(0, 7) !== anchor.slice(0, 7)
                const today = ctx.showToday && iso === data.today
                return (
                  <td key={iso} className={[today ? 'is-today' : '', outside ? 'is-outside' : ''].filter(Boolean).join(' ')}>
                    <span className="vis-cal__num">{Number(iso.slice(8))}{today && <span className="visually-hidden"> (today)</span>}</span>
                    {items.length > 0 && (
                      <button type="button" {...ctx.props(dayMark(iso, items), 'vis-cal__day')}>
                        <span aria-hidden="true">{items.slice(0, 3).map((m) => glyph(m) || '•').join('')}{items.length > 3 ? '+' : ''}</span>
                      </button>
                    )}
                  </td>
                )
              })}
            </tr>
          ))}
        </tbody>
      </table>
      {data.today && <Button icon={month ? CalendarDays : CalendarRange} variant="tertiary" className="btn--small" aria-pressed={month} onClick={() => setMonth(!month)}>Whole month</Button>}
    </div>
  )
}

/** A day split into time lanes. Marks with minutes are placed to scale; others are listed in order, as the server wrote their times. */
export function Lanes({ ctx }: RenderProps) {
  const { data } = ctx
  const timed = data.marks.filter((m) => m.start !== undefined)
  const min = Math.min(...timed.map((m) => m.start!))
  const max = Math.max(...timed.map((m) => m.finish ?? m.start! + 30))
  const length = max - min || 1
  return (
    <ul className="vis-lanes">
      {groupBy(data.marks, (m) => m.lane ?? '').map(([lane, marks]) => {
        const scaled = marks.every((m) => m.start !== undefined)
        const rows = scaled ? packLanes(marks.map((m) => ({ from: m.start!, to: m.finish ?? m.start! + 30 }))) : []
        return (
          <li key={lane} className="vis-lanes__lane">
            <span className="vis-lanes__name">{lane}</span>
            <span className={scaled ? 'vis-lanes__track' : 'vis-lanes__list'} style={scaled ? { ['--rows' as string]: Math.max(1, ...rows.map((r) => r + 1)) } : undefined}>
              {marks.map((m, i) => (
                <button key={m.id} type="button" style={scaled ? { left: percent((m.start! - min) / length), width: percent(((m.finish ?? m.start! + 30) - m.start!) / length), ['--row' as string]: rows[i] } : undefined} {...ctx.props(m, 'vis-lanes__block')}>
                  <span aria-hidden="true">{glyph(m)}</span> {m.time} {m.label}
                </button>
              ))}
            </span>
          </li>
        )
      })}
    </ul>
  )
}
