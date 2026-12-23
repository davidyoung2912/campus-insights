import { valueWords } from '../../logic/model'
import { barScale, percent } from '../../logic/layout'
import { glyph, type RenderProps } from '../context'

/** One value against its threshold or limit, from zero. Several marks give several gauges. */
export default function Gauge({ ctx }: RenderProps) {
  const { data } = ctx
  return (
    <ul className="vis-gauges">
      {data.marks.map((m) => {
        const limit = m.target ?? data.limit
        const scale = barScale([m], limit ?? undefined)
        const limitText = m.targetText ?? data.limitText
        return (
          <li key={m.id}>
            <button type="button" {...ctx.props(m, 'vis-gauge')}>
              <span className="vis-gauge__label"><span aria-hidden="true">{glyph(m)}</span> {m.label}</span>
              <span className="vis-gauge__track" aria-hidden="true">
                <span className="vis-gauge__fill" style={{ width: m.hidden ? '100%' : percent(scale(m.value)) }} />
                {ctx.showTarget && limit != null && <span className="vis-gauge__limit" style={{ left: percent(scale(limit)) }} />}
              </span>
              <span className="vis-gauge__value">{valueWords(m)}{ctx.showTarget && limitText ? `, ${data.limitWord ?? 'limit'} ${limitText}` : ''}</span>
            </button>
          </li>
        )
      })}
    </ul>
  )
}
