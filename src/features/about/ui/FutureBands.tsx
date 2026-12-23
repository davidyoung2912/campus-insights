import type { Future, Horizon, Idea } from '../domain/future/types'
import { Band } from './Blocks'

const HORIZONS: readonly { key: Horizon; title: string; lead: string }[] = [
  { key: 'NEXT', title: 'Closest to hand', lead: 'Builds on what is there now.' },
  { key: 'LATER', title: 'Further on', lead: 'Needs new data, decisions or reviews first.' },
  { key: 'BEYOND', title: 'Longer view', lead: 'Worth designing toward, with the most to settle.' },
]

function Card({ idea }: { idea: Idea }) {
  return (
    <li className="mk-agent">
      <header><h3>{idea.title}</h3><span className="badge badge--neutral">Idea</span></header>
      <dl>
        <dt>How it would work</dt><dd>{idea.design}</dd>
        <dt>What it would help</dt><dd>{idea.helps}</dd>
        <dt>First we would need</dt><dd>{idea.first}</dd>
      </dl>
    </li>
  )
}

/** Design thoughts for later, by how far off they are. None of it is built or promised. */
export function FutureBands({ id, title, plan }: { id: string; title: string; plan: Future }) {
  return (
    <>
      <Band id={id} title={title} lead={plan.lead}>
        <p className="muted">These are design ideas. None is built, scheduled or promised.</p>
      </Band>
      {HORIZONS.map((h, i) => {
        const ideas = plan.ideas.filter((x) => x.horizon === h.key)
        return ideas.length === 0 ? null : (
          <Band key={h.key} id={id + '-' + h.key.toLowerCase()} title={h.title} lead={h.lead} tone={i % 2 ? undefined : 'warm'}>
            <ul className="mk-agents">{ideas.map((x) => <Card key={x.title} idea={x} />)}</ul>
          </Band>
        )
      })}
    </>
  )
}
