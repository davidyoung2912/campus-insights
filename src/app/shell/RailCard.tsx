import { useEffect, useState } from 'react'
import { Link, useLocation } from 'react-router'
import type { WinstonPageData } from '../../shared/api/types'
import { deviceStore } from '../../shared/data/deviceStorage'
import { Button } from '../../shared/ui/Button'
import { History, Pin, PinOff } from '../../shared/ui/icons'
import { useWorkspace } from '../../shared/workspace/useWorkspace'
import { MAX_RAIL_PINS, isRailPinned, parseRailMemory, railRows, railStorageKey, toggleRailPin, withRailVisit, type RailMemory } from '../routes/railCard'

const load = (key: string): RailMemory => parseRailMemory(deviceStore()?.getItem(key) ?? null)

/** The card under the left rail (wide screens only, by CSS): pin the current page and jump back to pinned and recent ones. Kept on this device. */
export function RailCard({ page, pages }: { page: WinstonPageData | undefined; pages: readonly WinstonPageData[] }) {
  const { owner } = useWorkspace()
  const { pathname } = useLocation()
  const storageKey = railStorageKey(owner.userId ?? '', owner.persona ?? '')
  const entry = page ? { key: page.key, title: page.title, path: pathname } : null
  const [state, setState] = useState(() => ({ storageKey, memory: load(storageKey) }))
  const saved = state.storageKey === storageKey ? state.memory : load(storageKey)
  const memory = entry ? withRailVisit(saved, entry) : saved
  if (memory !== state.memory || storageKey !== state.storageKey) setState({ storageKey, memory })
  useEffect(() => {
    try { deviceStore()?.setItem(state.storageKey, JSON.stringify(state.memory)) } catch { /* a blocked store only means nothing is remembered */ }
  }, [state])

  const rows = railRows(memory, page?.key ?? null, new Set(pages.map((p) => p.key)))
  if (!entry && rows.length === 0) return null
  const pinned = !!entry && isRailPinned(memory, entry.key)
  const full = !pinned && memory.pins.length >= MAX_RAIL_PINS
  return (
    <section className="rail-card" aria-labelledby="rail-card-title">
      <h2 id="rail-card-title" className="rail-card__title">Pinned and recent</h2>
      {rows.length > 0 && (
        <ul className="rail-card__list">
          {rows.map((r) => {
            const Icon = r.pinned ? Pin : History
            return (
              <li key={r.key}>
                <Link className="rail-card__link" to={r.path} aria-current={r.path === pathname ? 'page' : undefined}>
                  <Icon aria-hidden="true" />
                  <span>{r.title}</span>
                  <span className="visually-hidden">{r.pinned ? ', pinned' : ', recent'}</span>
                </Link>
              </li>
            )
          })}
        </ul>
      )}
      {entry && <Button icon={pinned ? PinOff : Pin} variant="secondary" disabled={full} onClick={() => setState({ storageKey, memory: toggleRailPin(memory, entry) })}>{pinned ? 'Unpin this page' : 'Pin this page'}</Button>}
      {full && <p className="rail-card__note">Unpin a page to pin another.</p>}
    </section>
  )
}
