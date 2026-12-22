import { Link } from 'react-router'
import { Band } from '../../ui/Blocks'
import { VISION_LADDER } from '../domain/vision'

/** Today, What's Next and the North Star, side by side, so a reader always knows which of the three a page is about. */
export function VisionLadder({ here, links = {} }: { here: 'next' | 'vision'; links?: Readonly<Partial<Record<'today' | 'next' | 'vision', string>>> }) {
  return (
    <Band id="ns-ladder" title="Built, next and North Star" lead="Three different things, kept apart.">
      <ol className="mk-grid mk-grid--3">
        {VISION_LADDER.map((r) => {
          const to = r.key === here ? undefined : links[r.key]
          return (
            <li key={r.key} className="mk-tile" aria-current={r.key === here ? 'step' : undefined}>
              <h3>{to ? <Link to={to}>{r.title}</Link> : r.title}</h3>
              <p>{r.text}</p>
              {r.key === here && <p className="mk-tag">You are here</p>}
            </li>
          )
        })}
      </ol>
    </Band>
  )
}
