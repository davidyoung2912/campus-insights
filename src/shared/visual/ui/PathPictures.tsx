import { Companion } from '../../ui/Companion'
import { stateWords } from '../logic/model'
import { glyph, type RenderProps } from './context'

/** Journey (named stages with a "you are here" companion), Flow (the same path with fixed words) and Steps (a compact stepper). */
export function Path({ ctx, kind }: RenderProps & { kind: 'journey' | 'flow' | 'steps' }) {
  return (
    <ol className={`vis-path vis-path--${kind}`}>
      {ctx.data.marks.map((m, i) => (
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
