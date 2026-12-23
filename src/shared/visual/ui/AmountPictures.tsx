import { dateAxis } from '../logic/dates'
import { dayText, stateWords, valueWords } from '../logic/model'
import { arcPath, barScale, placeNames, percent, ringFraction, splitShares } from '../logic/layout'
import { glyph, type RenderProps } from './context'

/** Done of total: an arc and the items themselves. */
export function Ring({ ctx }: RenderProps) {
  const filled = ringFraction(ctx.data.marks, ctx.data.limit)
  return (
    <div className="vis-ring">
      <svg viewBox="0 0 100 100" className="vis-ring__svg" aria-hidden="true" focusable="false">
        <circle cx="50" cy="50" r="40" className="vis-ring__rest" />
        {filled > 0 && <path d={arcPath(50, 50, 40, 0, filled * 360)} className="vis-ring__done" />}
        {ctx.data.limitText && <text x="50" y="55" textAnchor="middle">{ctx.data.limitText}</text>}
      </svg>
      <ul className="vis-ring__items">
        {ctx.data.marks.map((m) => (
          <li key={m.id}><button type="button" {...ctx.props(m, 'vis-chip')}><span aria-hidden="true">{glyph(m)}</span> {m.label}</button></li>
        ))}
      </ul>
    </div>
  )
}

/** One bar in labelled parts. */
export function Split({ ctx }: RenderProps) {
  const shares = splitShares(ctx.data.marks)
  return (
    <div className="vis-split">
      <div className="vis-split__bar">
        {ctx.data.marks.map((m, i) => (shares[i]! > 0 ? <button key={m.id} type="button" style={{ width: percent(shares[i]!) }} {...ctx.props(m, 'vis-split__part')}><span aria-hidden="true">{glyph(m)}</span></button> : null))}
      </div>
      <ul className="vis-split__key">
        {ctx.data.marks.map((m) => (
          <li key={m.id} className={`vis-tone--${m.state ?? 'neutral'}${m.hidden ? ' is-hidden' : ''}`}><span className="vis-swatch" aria-hidden="true">{glyph(m)}</span> {m.label} <strong>{valueWords(m)}</strong></li>
        ))}
      </ul>
    </div>
  )
}

/** Labelled bars from zero, with an optional target tick. */
export function Bars({ ctx }: RenderProps) {
  const scale = barScale(ctx.data.marks, ctx.data.limit)
  return (
    <ul className="vis-bars">
      {ctx.data.marks.map((m) => (
        <li key={m.id}>
          <button type="button" {...ctx.props(m, 'vis-bars__row')}>
            <span className="vis-bars__label">{m.label}</span>
            <span className="vis-bars__track" aria-hidden="true">
              <span className="vis-bars__fill" style={{ width: m.hidden ? '100%' : percent(scale(m.value)) }} />
              {ctx.showTarget && m.target != null && !m.hidden && <span className="vis-bars__target" style={{ left: percent(scale(m.target)) }} />}
            </span>
            <span className="vis-bars__value">{valueWords(m)}{ctx.showTarget && m.targetText ? ` (${m.targetText})` : ''}</span>
          </button>
        </li>
      ))}
    </ul>
  )
}

const DOT_W = 320
const DOT_H = 120
/** Past these many points the words under and over them would run into each other (starting values, untuned). */
const VALUE_LABELS = 8
const NAME_LABELS = 5

/** Points by date, or in order, at a height that starts at zero. */
export function Dots({ ctx }: RenderProps) {
  const { marks } = ctx.data
  const axis = dateAxis(marks.map((m) => m.date))
  const scale = barScale(marks, ctx.data.limit)
  const hasValue = marks.some((m) => typeof m.value === 'number')
  const values = hasValue && marks.length <= VALUE_LABELS
  const names = marks.length <= NAME_LABELS
  const xs = marks.map((m, i) => 20 + (axis?.at(m.date) ?? (i + 0.5) / marks.length) * (DOT_W - 40))
  // Points close in date put their names on further rows, so none run together.
  const placed = names ? placeNames(marks.map((m, i) => ({ x: xs[i]!, text: m.label })), DOT_W) : []
  const nameRows = Math.max(1, ...placed.map((p) => p.row + 1))
  return (
    <svg viewBox={`0 0 ${DOT_W} ${DOT_H + (names ? 21 + 13 * nameRows : 22)}`} className="vis-dots" role="group" aria-label={ctx.data.title}>
      <line x1="8" x2={DOT_W - 8} y1={DOT_H} y2={DOT_H} className="vis-axis" />
      {marks.map((m, i) => {
        const x = xs[i]!
        const y = hasValue ? DOT_H - 10 - (m.hidden ? 0 : scale(m.value)) * (DOT_H - 34) : DOT_H / 2
        return (
          <g key={m.id} role="button" {...ctx.props(m, 'vis-dot')}>
            <circle cx={x} cy={y} r="18" className="vis-hit" />
            <circle cx={x} cy={y} r="9" className="vis-fill" />
            <text x={x} y={y + 4} textAnchor="middle" className="vis-dot__glyph" aria-hidden="true">{glyph(m)}</text>
            <text x={x} y={DOT_H + 16} textAnchor="middle" className="vis-small" aria-hidden="true">{m.date ? dayText(m.date) : stateWords(m)}</text>
            {values && !m.hidden && <text x={x} y={y - 13} textAnchor="middle" className="vis-small vis-small--strong" aria-hidden="true">{valueWords(m)}</text>}
            {names && <text x={placed[i]!.x} y={DOT_H + 29 + 13 * placed[i]!.row} textAnchor="middle" className="vis-small" aria-hidden="true">{m.label}</text>}
          </g>
        )
      })}
    </svg>
  )
}
