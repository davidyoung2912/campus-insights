import { createElement, useId, useRef, useState, type KeyboardEvent, type ReactNode } from 'react'
import type { LucideIcon } from '../../../shared/ui/icons'
import { tabAfter } from '../domain/path'

export interface Tab { label: string; icon: LucideIcon; content: ReactNode }

/**
 * Several parts of a page in one place, one at a time. Every panel stays in the document (hidden), and printing shows them all, so nothing is lost by folding it.
 * Arrow keys, Home and End move between tabs.
 */
export function Tabs({ label, tabs, initial = 0 }: { label: string; tabs: readonly Tab[]; initial?: number }) {
  const id = useId()
  const [at, setAt] = useState(initial)
  const list = useRef<HTMLDivElement>(null)
  const onKey = (e: KeyboardEvent<HTMLButtonElement>) => {
    const next = tabAfter(at, e.key, tabs.length)
    if (next === null) return
    e.preventDefault()
    setAt(next)
    list.current?.querySelectorAll<HTMLButtonElement>('[role="tab"]')[next]?.focus()
  }
  return (
    <div className="mk-tabs">
      <div ref={list} className="mk-tabs__list" role="tablist" aria-label={label}>
        {tabs.map((t, i) => (
          <button key={t.label} type="button" role="tab" id={`${id}t${i}`} aria-controls={`${id}p${i}`} aria-selected={i === at} tabIndex={i === at ? 0 : -1} className="mk-tab" onClick={() => setAt(i)} onKeyDown={onKey}>
            {createElement(t.icon, { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{t.label}
          </button>
        ))}
      </div>
      {tabs.map((t, i) => (
        <div key={t.label} role="tabpanel" id={`${id}p${i}`} aria-labelledby={`${id}t${i}`} hidden={i !== at} className="mk-tabs__panel">{t.content}</div>
      ))}
    </div>
  )
}
