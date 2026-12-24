import { Link, useLocation } from 'react-router'
import { Button } from '../ui/Button'
import { History, Pin, PinOff } from '../ui/icons'
import type { RailPagesState } from './useRailPages'

/** The card's group of pinned and recent pages, with the button that pins the page on screen. */
export function RailPages({ pages }: { pages: RailPagesState }) {
  const { pathname } = useLocation()
  const { rows, entry, pinned, full, empty, toggle } = pages
  if (empty) return null
  return (
    <div className="rail-card__group">
      {rows.length > 0 && (
        <ul className="rail-card__list" aria-label="Pinned and recent">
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
      {entry && <Button icon={pinned ? PinOff : Pin} variant="secondary" disabled={full} onClick={toggle}>{pinned ? 'Unpin this page' : 'Pin this page'}</Button>}
      {full && <p className="rail-card__note">Unpin a page to pin another.</p>}
    </div>
  )
}
