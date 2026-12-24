import { useEffect, useState } from 'react'
import { CircleCheck, TriangleAlert, WifiOff } from '../../../shared/ui/icons'
import { LAST_SYNC, SYNC_ITEMS } from '../domain/sample'

/** How long the pretend connection stays off. */
const PRETEND_OFFLINE_MS = 3000

/** The Save & Sync mock. The button pretends the connection dropped: two items wait, then go. */
export default function SaveSync() {
  const [run, setRun] = useState<'idle' | 'offline' | 'done'>('idle')
  useEffect(() => {
    if (run !== 'offline') return
    const timer = setTimeout(() => setRun('done'), PRETEND_OFFLINE_MS)
    return () => clearTimeout(timer)
  }, [run])
  const offline = run === 'offline'
  const held = SYNC_ITEMS.filter((i) => i.held).length
  return (
    <div className="rail-card__group">
      <p className="rail-card__note" role="status"><span className="rail-card__tag">Sample</span> <strong>{offline ? `Offline · ${held} pending` : 'All saved'}</strong></p>
      <p className="rail-card__note">{run === 'done' ? 'Synced just now.' : `Last sync ${LAST_SYNC}`}</p>
      <ul className="rail-card__list" aria-label="Items">
        {SYNC_ITEMS.map((i) => {
          const pending = offline && i.held
          const Icon = pending ? TriangleAlert : CircleCheck
          return (
            <li key={i.name} className="rail-card__feed">
              <Icon aria-hidden="true" />
              <span>{i.name}</span>
              <strong>{pending ? 'Pending' : 'Synced'}</strong>
            </li>
          )
        })}
      </ul>
      <button type="button" className="rail-card__link rail-card__link--button" disabled={offline} onClick={() => setRun('offline')}>
        <WifiOff aria-hidden="true" className="btn__icon" />
        <span>Simulate offline</span>
      </button>
    </div>
  )
}
