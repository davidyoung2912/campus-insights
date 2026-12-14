import { createElement, useId, useRef, useState, type KeyboardEvent, type ReactNode } from 'react'
import { useSearchParams } from 'react-router'
import type { LucideIcon } from '../../../shared/ui/icons'
import { tabAfter } from '../domain/path'

export interface Tab { label: string; icon: LucideIcon; content: ReactNode; /** Drawn in the What's Next yellow so it catches the eye. */ accent?: boolean }

const slug = (s: string) => s.toLowerCase().replace(/[^a-z]+/g, '-').replace(/^-|-$/g, '')

/**
 * Several parts of a page in one place, one at a time. Every panel stays in the document (hidden), and printing shows them all, so nothing is lost by folding it.
 * Arrow keys, Home and End move between tabs. `page` makes it the sub-page bar of a whole page (Overview, Details, What's Next): the bar sits in the page width, only the open
 * panel is drawn (a panel can be heavy), and the choice is kept in the address as ?view=.
 */
export function Tabs({ label, tabs, initial = 0, page = false }: { label: string; tabs: readonly Tab[]; initial?: number; page?: boolean }) {
  const id = useId()
  const [params, setParams] = useSearchParams()
  const fromUrl = page ? tabs.findIndex((t) => slug(t.label) === params.get('view')) : -1
  const [local, setLocal] = useState(initial)
  const at = fromUrl >= 0 ? fromUrl : page ? 0 : local
  const setAt = (i: number) => {
    if (i !== at) requestAnimationFrame(toTop)
    if (!page) { setLocal(i); return }
    setParams((p) => { const n = new URLSearchParams(p); n.delete('part'); if (i === 0) n.delete('view'); else n.set('view', slug(tabs[i]!.label)); return n }, { replace: true })
  }
  const list = useRef<HTMLDivElement>(null)
  const root = useRef<HTMLDivElement>(null)
  /** A new tab starts at its own top, without moving the rest of the page. */
  const toTop = () => {
    const sticky = parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--sticky-top')) || 0
    // A whole-page bar goes back to where the sub page begins, just under the menu, so the hero stays out of the way; a folded section brings its own tab row back into view.
    const top = (page ? root.current : list.current)?.getBoundingClientRect().top ?? 0
    if (top < sticky) window.scrollBy(0, top - sticky)
  }
  const onKey = (e: KeyboardEvent<HTMLButtonElement>) => {
    const next = tabAfter(at, e.key, tabs.length)
    if (next === null) return
    e.preventDefault()
    setAt(next)
    list.current?.querySelectorAll<HTMLButtonElement>('[role="tab"]')[next]?.focus()
  }
  const bar = (
    <div ref={list} className="mk-tabs__list" role="tablist" aria-label={label}>
      {tabs.map((t, i) => (
        <button key={t.label} type="button" role="tab" id={`${id}t${i}`} aria-controls={`${id}p${i}`} aria-selected={i === at} tabIndex={i === at ? 0 : -1} className={t.accent ? 'mk-tab mk-tab--next' : 'mk-tab'} onClick={() => setAt(i)} onKeyDown={onKey}>
          {createElement(t.icon, { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{t.label}
        </button>
      ))}
    </div>
  )
  return (
    <div ref={root} className={page ? 'mk-tabs mk-tabs--page' : 'mk-tabs'}>
      {page ? <div className="mk-wrap mk-tabs__bar">{bar}</div> : bar}
      {tabs.map((t, i) => (
        <div key={t.label} role="tabpanel" id={`${id}p${i}`} aria-labelledby={`${id}t${i}`} hidden={i !== at} className="mk-tabs__panel">{page && i !== at ? null : t.content}</div>
      ))}
    </div>
  )
}
