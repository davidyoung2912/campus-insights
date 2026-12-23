import { createElement, useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { ChevronDown, ChevronUp, type LucideIcon } from './icons'

/**
 * A large group of buttons or links, folded away on a phone: one button says where you are and opens the whole set. From 40rem up the button is gone and the wrappers are
 * `display: contents`, so the group is laid out as if they were not there. Choosing something, Escape or a tap outside closes it. `overlay` floats the open set over the page,
 * for bars that stick to the top; otherwise it opens in place. `always` folds it at every width, with a button sized to its words, and `primary` draws that button as an action.
 */
export function PhoneMenu({ label, current, icon, extra, overlay = false, always = false, primary = false, children }: { /** What the set is, for screen readers. */ label: string; current: string; icon: LucideIcon; /** Drawn after the name, such as a count needing attention. */ extra?: ReactNode; overlay?: boolean; always?: boolean; primary?: boolean; children: ReactNode }) {
  const [open, setOpen] = useState(false)
  const id = useId()
  const root = useRef<HTMLDivElement>(null)
  const toggle = useRef<HTMLButtonElement>(null)
  const panel = useRef<HTMLDivElement>(null)
  // Choosing closes it. Only the click on its way up from a button or link inside is watched, so keyboard behaviour stays with those.
  useEffect(() => {
    const el = panel.current
    if (!el) return
    const chosen = (e: MouseEvent) => {
      if (!(e.target as HTMLElement).closest('a, button')) return
      setOpen(false)
      toggle.current?.focus({ preventScroll: true })
    }
    el.addEventListener('click', chosen)
    return () => el.removeEventListener('click', chosen)
  }, [])
  useEffect(() => {
    if (!open) return
    const outside = (e: PointerEvent) => { if (!root.current?.contains(e.target as Node)) setOpen(false) }
    const escape = (e: KeyboardEvent) => { if (e.key === 'Escape') { setOpen(false); toggle.current?.focus() } }
    document.addEventListener('pointerdown', outside)
    document.addEventListener('keydown', escape)
    return () => { document.removeEventListener('pointerdown', outside); document.removeEventListener('keydown', escape) }
  }, [open])
  return (
    <div ref={root} className={`phone-menu${overlay ? ' phone-menu--overlay' : ''}${always ? ' phone-menu--always' : ''}`}>
      <button ref={toggle} type="button" className={`btn ${primary ? 'btn--primary' : 'btn--secondary'} phone-menu__toggle`} aria-expanded={open} aria-controls={id} onClick={() => setOpen(!open)}>
        {createElement(icon, { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}
        <span className="phone-menu__current"><span className="visually-hidden">{label}: </span>{current}</span>
        {extra}
        {createElement(open ? ChevronUp : ChevronDown, { 'aria-hidden': true, focusable: 'false', className: 'phone-menu__chevron' })}
      </button>
      <div ref={panel} id={id} className={open ? 'phone-menu__panel phone-menu__panel--open' : 'phone-menu__panel'}>{children}</div>
    </div>
  )
}
