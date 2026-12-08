import { useEffect, useId, useRef, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { X, type LucideIcon } from './icons'
import { useLatest } from '../hooks/useLatest'
import { titleCase } from './titleCase'

/**
 * A panel docked to the right edge on wide screens, with the same header as a dialog. It is not modal: the page stays usable and focus is never trapped. Opening moves focus to the
 * panel, Escape (while focus is inside it) and Close both close it, and focus returns to what opened it. The page makes room for it (see components.css).
 */
export function DockPanel({ title, subtext, icon: Icon, onClose, compact, children }: { title: string; subtext?: string; icon: LucideIcon; onClose: () => void; compact?: boolean; children: ReactNode }) {
  const ref = useRef<HTMLElement>(null)
  const titleId = useId()
  const close = useLatest(onClose)
  useEffect(() => {
    const opener = document.activeElement
    const panel = ref.current
    panel?.focus()
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape' && !e.defaultPrevented) close() }
    panel?.addEventListener('keydown', onKey)
    return () => {
      panel?.removeEventListener('keydown', onKey)
      // Give focus back only if it is still in the panel (or lost with it); a person who moved to the page keeps their place.
      const active = document.activeElement
      if (opener instanceof HTMLElement && opener.isConnected && (active === document.body || panel?.contains(active))) opener.focus()
    }
  }, [close])
  return createPortal(
    <aside ref={ref} className="dock" aria-labelledby={titleId} tabIndex={-1}>
      <div className={compact ? 'dialog__head dialog__head--compact' : 'dialog__head'}>
        <div className="dialog__row">
          <Icon aria-hidden="true" className="dialog__icon" />
          <h2 id={titleId}>{titleCase(title)}</h2>
        </div>
        {subtext && <p className="dialog__subtext">{subtext}</p>}
        <button type="button" className="page-header__back dialog__close" onClick={onClose}>
          <X aria-hidden="true" />
          <span>Close</span>
        </button>
      </div>
      <div className="dialog__body">{children}</div>
    </aside>,
    document.body,
  )
}
