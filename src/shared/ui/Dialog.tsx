import { useId, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { X, type LucideIcon } from './icons'
import { useDialog } from '../hooks/useDialog'
import { titleCase } from './titleCase'

interface DialogProps {
  /** The dialog's name: its one heading. */
  title: string
  /** One line saying what the dialog is for. Give one, so every modal reads the same way; only a panel whose title says it all leaves it out. */
  subtext?: string
  /** The icon shown before the title. Decorative: the title is the name. */
  icon: LucideIcon
  /** Leave out for a wait dialog that cannot be dismissed: it then has no Close button and Escape does nothing. */
  onClose?: () => void
  /** A shorter header, for a panel where the content matters more than the heading. */
  compact?: boolean
  children: ReactNode
}

/**
 * A modal dialog with a coloured header (icon and title, one line of subtext, and a Close button under them in the same pill style and place as a page header's Back button), like a page header: a centred panel at every screen size, scrolling inside if its content is taller than the screen. Focus moves in and is
 * trapped, Escape and the Close button both close it, and focus returns to what opened it (see useDialog). It always has a Close button, so
 * closing never depends on a gesture. Tapping outside does not close it: a stray tap should not throw away what someone was doing.
 */
export function Dialog({ title, subtext, icon: Icon, onClose, compact, children }: DialogProps) {
  const ref = useDialog<HTMLDivElement>(onClose)
  const titleId = useId()
  const descId = useId()
  return createPortal(
    <div className="dialog-backdrop">
      <div ref={ref} className="dialog" role="dialog" aria-modal="true" aria-labelledby={titleId} aria-describedby={subtext ? descId : undefined} tabIndex={-1}>
        <div className={compact ? 'dialog__head dialog__head--compact' : 'dialog__head'}>
          <div className="dialog__row">
            <Icon aria-hidden="true" className="dialog__icon" />
            <h2 id={titleId}>{titleCase(title)}</h2>
          </div>
          {subtext && <p id={descId} className="dialog__subtext">{subtext}</p>}
          {onClose && (
            <button type="button" className="page-header__back dialog__close" onClick={onClose}>
              <X aria-hidden="true" />
              <span>Close</span>
            </button>
          )}
        </div>
        <div className="dialog__body">{children}</div>
      </div>
    </div>,
    document.body,
  )
}
