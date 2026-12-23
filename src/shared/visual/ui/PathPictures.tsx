import { Companion } from '../../ui/Companion'
import { groupBy } from '../logic/layout'
import { stateWords, type Mark } from '../logic/model'
import { glyph, type RenderProps } from './context'

/** Journey (named stages with a "you are here" companion), Flow (the same path with fixed words) and Steps (a compact stepper). */
export function Path({ ctx, kind }: RenderProps & { kind: 'journey' | 'flow' | 'steps' }) {
  // Marks with a group are one path per group (several items each with its own stepper).
  if (!ctx.data.marks.some((m) => m.group)) return <Stages ctx={ctx} kind={kind} marks={ctx.data.marks} />
  return (
    <div className="vis-paths">
      {groupBy(ctx.data.marks, (m) => m.group ?? '').map(([group, marks]) => (
        <div key={group} className="vis-paths__item" role="group" aria-label={group}>
          <span className="vis-paths__name">{group}</span>
          <Stages ctx={ctx} kind={kind} marks={marks} />
        </div>
      ))}
    </div>
  )
}

function Stages({ ctx, kind, marks }: RenderProps & { kind: 'journey' | 'flow' | 'steps'; marks: readonly Mark[] }) {
  return (
    <ol className={`vis-path vis-path--${kind}`}>
      {marks.map((m, i) => (
        <li key={m.id} className="vis-path__stage">
          {kind === 'journey' && m.state === 'current' && <Companion pose="hello" size={40} className="vis-path__here" />}
          <button type="button" {...ctx.props(m, 'vis-path__mark')}>
            <span className="vis-path__dot" aria-hidden="true">{kind === 'flow' ? i + 1 : glyph(m)}</span>
            <span className="vis-path__label">{m.label}</span>
            {kind !== 'flow' && stateWords(m) && <span className="vis-path__state">{stateWords(m)}</span>}
          </button>
        </li>
      ))}
    </ol>
  )
}
