import { useEffect, useState } from 'react'
import { Link, useLocation } from 'react-router'
import type { WinstonPageData } from '../../shared/api/types'
import { scopeLabel } from '../../shared/context/contextModel'
import { deviceStore } from '../../shared/data/deviceStorage'
import { useDemoDate } from '../../shared/demo/useDemoDate'
import { Button } from '../../shared/ui/Button'
import { ArrowRight, History, Pin, PinOff } from '../../shared/ui/icons'
import { useWorkspace } from '../../shared/workspace/useWorkspace'
import { MAX_RAIL_PINS, isRailPinned, parseRailMemory, railRows, railScopeLine, railStorageKey, toggleRailPin, withRailVisit, type RailMemory } from '../routes/railCard'
import { relatedRows } from '../routes/relatedPages'

const load = (key: string): RailMemory => parseRailMemory(deviceStore()?.getItem(key) ?? null)

/** The card under the left rail (wide screens only, by CSS): the as-of date and scope, then pin the current page and jump back to pinned and recent ones, kept on this device, and go on to related pages. */
export function RailCard({ page, pages }: { page: WinstonPageData | undefined; pages: readonly WinstonPageData[] }) {
  const { owner, usesContext, filters, selection } = useWorkspace()
  const today = useDemoDate().data?.data.today
  const line = railScopeLine(today, usesContext && filters && selection ? scopeLabel(selection, filters) : undefined)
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
  const related = relatedRows(page?.key ?? null, pages, new Set(rows.map((r) => r.key)))
  const hasPages = !!entry || rows.length > 0
  if (!hasPages && !line) return null
  const pinned = !!entry && isRailPinned(memory, entry.key)
  const full = !pinned && memory.pins.length >= MAX_RAIL_PINS
  return (
    <section className="rail-card" aria-label={hasPages ? 'Pinned and recent' : 'Current view'}>
      {line && <p className="rail-card__scope">{line}</p>}
      {hasPages && <h2 className="rail-card__title">Pinned and recent</h2>}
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
      {related.length > 0 && (
        <>
          <h2 className="rail-card__title">Related</h2>
          <ul className="rail-card__list">
            {related.map((r) => (
              <li key={r.key}>
                <Link className="rail-card__link" to={r.path}>
                  <ArrowRight aria-hidden="true" />
                  <span>{r.title}</span>
                </Link>
              </li>
            ))}
          </ul>
        </>
      )}
    </section>
  )
}
