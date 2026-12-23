import { groupBy } from '../logic/layout'
import { stateWords, valueWords } from '../logic/model'
import { glyph, type RenderProps } from './context'

/** A grid of labelled states, one row per group. */
export function Tiles({ ctx }: RenderProps) {
  return (
    <div className="vis-tiles">
      {groupBy(ctx.data.marks, (m) => m.group ?? '').map(([group, marks]) => (
        <div key={group} className="vis-tiles__row" role="group" aria-label={group || ctx.data.title}>
          {group && <span className="vis-tiles__name">{group}</span>}
          <div className="vis-tiles__grid">
            {marks.map((m) => (
              <button key={m.id} type="button" {...ctx.props(m, 'vis-tile')}>
                <span className="vis-tile__glyph" aria-hidden="true">{glyph(m)}</span>
                <span className="vis-tile__label">{m.label}</span>
                <span className="vis-tile__state">{[stateWords(m), valueWords(m)].filter(Boolean).join(' ')}</span>
              </button>
            ))}
          </div>
        </div>
      ))}
    </div>
  )
}

/** Who owes whom: a mark from its lane to its group, with the amount as the server wrote it. */
export function Arrows({ ctx }: RenderProps) {
  return (
    <ul className="vis-arrows">
      {ctx.data.marks.map((m) => (
        <li key={m.id}>
          <button type="button" {...ctx.props(m, 'vis-arrows__row')}>
            <span className="vis-arrows__end">{m.lane}</span>
            <span className="vis-arrows__line"><span className="vis-arrows__amount">{valueWords(m) || m.label}</span><span className="vis-arrows__head" aria-hidden="true">→</span></span>
            <span className="vis-arrows__end">{m.group}</span>
          </button>
        </li>
      ))}
    </ul>
  )
}
