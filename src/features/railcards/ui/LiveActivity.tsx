import { useEffect, useState } from 'react'
import { Pause, Play } from '../../../shared/ui/icons'
import { LIVE_EVENTS } from '../domain/sample'
import { CardLink } from './CardLink'

/** How long between the pretend events. */
const PRETEND_ARRIVAL_MS = 2500

/** The Live Activity mock. Events arrive one at a time, newest first, without moving; Pause holds them back. */
export default function LiveActivity({ onOpen }: { onOpen: (drawer: 'signals') => void }) {
  const [arrived, setArrived] = useState(0)
  const [paused, setPaused] = useState(false)
  const all = arrived >= LIVE_EVENTS.length
  useEffect(() => {
    if (paused || all) return
    const timer = setTimeout(() => setArrived((n) => n + 1), PRETEND_ARRIVAL_MS)
    return () => clearTimeout(timer)
  }, [arrived, paused, all])
  const Icon = paused ? Play : Pause
  return (
    <div className="rail-card__group">
      <p className="rail-card__note" role="status"><span className="rail-card__tag">Sample</span> <strong>{all ? 'Up to date' : paused ? 'Paused' : 'Listening…'}</strong></p>
      <ul className="rail-card__list" role="log" aria-label="Events">
        {LIVE_EVENTS.slice(0, arrived).reverse().map((e) => (
          <li key={e.id} className="rail-card__change">
            <span className="rail-card__item"><strong>{e.title}</strong><br />{e.who} · {e.when}</span>
          </li>
        ))}
      </ul>
      {!all && (
        <button type="button" className="rail-card__link rail-card__link--button" onClick={() => setPaused(!paused)}>
          <Icon aria-hidden="true" className="btn__icon" />
          <span>{paused ? 'Resume' : 'Pause'}</span>
        </button>
      )}
      <CardLink label="Open in Signals" onClick={() => onOpen('signals')} />
    </div>
  )
}
