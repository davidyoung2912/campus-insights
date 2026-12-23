import { groupBy } from '../../logic/layout'
import { dayText, stateWords, valueWords } from '../../logic/model'
import { glyph, type RenderProps } from '../context'

/** Items in lanes by owner or state, oldest or soonest first. */
export default function Swimlanes({ ctx }: RenderProps) {
  return (
    <div className="vis-swim">
      {groupBy(ctx.data.marks, (m) => m.lane ?? '').map(([lane, marks]) => (
        <div key={lane} className="vis-swim__lane" role="group" aria-label={lane || ctx.data.title}>
          <span className="vis-lanes__name">{lane}</span>
          {[...marks].sort((a, b) => (a.date ?? '').localeCompare(b.date ?? '')).map((m) => (
            <button key={m.id} type="button" {...ctx.props(m, 'vis-swim__card')}>
              <span className="vis-swim__title"><span aria-hidden="true">{glyph(m)}</span> {m.label}</span>
              <span className="vis-swim__meta">{[m.date ? dayText(m.date) : '', stateWords(m), valueWords(m)].filter(Boolean).join(' · ')}</span>
            </button>
          ))}
        </div>
      ))}
    </div>
  )
}
