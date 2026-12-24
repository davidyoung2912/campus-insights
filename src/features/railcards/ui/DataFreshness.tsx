import { useEffect, useState } from 'react'
import { CircleCheck, RefreshCw, TriangleAlert } from '../../../shared/ui/icons'
import { DELAY_AFFECTS, FEEDS, LAST_REFRESHED } from '../domain/sample'
import { CardLink } from './CardLink'

/** How long the pretend refresh runs. */
const PRETEND_REFRESH_MS = 1500

/** The Data Freshness mock. One feed is late, and the card says so in words and an icon rather than showing a general all clear. */
export default function DataFreshness({ onOpen }: { onOpen: (drawer: 'trust') => void }) {
  const [run, setRun] = useState<'idle' | 'running' | 'done'>('idle')
  useEffect(() => {
    if (run !== 'running') return
    const timer = setTimeout(() => setRun('done'), PRETEND_REFRESH_MS)
    return () => clearTimeout(timer)
  }, [run])
  const late = FEEDS.filter((f) => f.delayed).length
  return (
    <div className="rail-card__group">
      <p className="rail-card__note"><span className="rail-card__tag">Sample</span> <strong>{late} feed delayed</strong></p>
      <p className="rail-card__note" role="status">
        {run === 'running' ? 'Refreshing…' : run === 'done' ? 'Checked just now. Maintenance is still delayed.' : `Last refreshed ${LAST_REFRESHED}`}
      </p>
      <ul className="rail-card__list" aria-label="Feeds">
        {FEEDS.map((f) => {
          const Icon = f.delayed ? TriangleAlert : CircleCheck
          return (
            <li key={f.name} className="rail-card__feed">
              <Icon aria-hidden="true" />
              <span>{f.name}<br />{f.updated}</span>
              <strong>{f.delayed ? 'Delayed' : 'Current'}</strong>
            </li>
          )
        })}
      </ul>
      <p className="rail-card__note">{DELAY_AFFECTS}</p>
      <button type="button" className="rail-card__link rail-card__link--button" disabled={run === 'running'} onClick={() => setRun('running')}>
        <RefreshCw aria-hidden="true" className="btn__icon" />
        <span>Refresh</span>
      </button>
      <CardLink label="Open in Trust" onClick={() => onOpen('trust')} />
    </div>
  )
}
