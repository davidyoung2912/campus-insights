import { createElement, useEffect, useId, useRef, useState } from 'react'
import { NavLink } from 'react-router'
import { titleCase } from '../../../shared/ui/titleCase'
import type { SitePage } from '../domain/content'
import { sitePath, type SiteConfig } from '../domain/siteConfig'
import { ChevronDown, ChevronUp, Info, Layers, type LucideIcon } from '../../../shared/ui/icons'

const icon = (i: LucideIcon, className = 'btn__icon') => createElement(i, { 'aria-hidden': true, focusable: 'false', className })

/**
 * The pages about the work, behind one button in the menu bar so they do not take a row of their own. The button names the page you are on when it is one of them.
 * Choosing a page, Escape, a tap outside or tabbing away closes it. On a phone the button is gone and the pages are listed inside the phone menu.
 */
export function WorkMenu({ site, icons, pages, here }: { site: SiteConfig; icons: Readonly<Record<string, LucideIcon>>; pages: readonly SitePage[]; here?: SitePage }) {
  const [open, setOpen] = useState(false)
  const id = useId()
  const root = useRef<HTMLLIElement>(null)
  const toggle = useRef<HTMLButtonElement>(null)
  useEffect(() => {
    if (!open) return
    const outside = (e: PointerEvent) => { if (!root.current?.contains(e.target as Node)) setOpen(false) }
    const escape = (e: KeyboardEvent) => { if (e.key === 'Escape') { setOpen(false); toggle.current?.focus() } }
    const left = (e: FocusEvent) => { if (!root.current?.contains(e.target as Node)) setOpen(false) }
    document.addEventListener('pointerdown', outside)
    document.addEventListener('keydown', escape)
    document.addEventListener('focusin', left)
    return () => { document.removeEventListener('pointerdown', outside); document.removeEventListener('keydown', escape); document.removeEventListener('focusin', left) }
  }, [open])
  const current = here?.group === 'work' ? here : undefined
  return (
    <li ref={root} className="mk-work">
      <button ref={toggle} type="button" className={current ? 'mk-nav__link mk-work__toggle mk-work__toggle--here' : 'mk-nav__link mk-work__toggle'} aria-expanded={open} aria-controls={id} onClick={() => setOpen(!open)}>
        {icon(current ? icons[current.path] ?? Info : Layers)}
        {current ? 'The Work: ' + titleCase(current.label) : 'The Work'}
        {icon(open ? ChevronUp : ChevronDown, 'mk-work__chevron')}
      </button>
      <span className="mk-work__label" id={id + '-label'}>The work</span>
      <ul id={id} className={open ? 'mk-work__panel mk-work__panel--open' : 'mk-work__panel'} aria-labelledby={id + '-label'}>
        {pages.map((p) => (
          <li key={p.path}>
            <NavLink to={p.href ?? sitePath(site, p.path)} end className="mk-nav__link mk-work__link" onClick={() => setOpen(false)}>
              {icon(icons[p.path] ?? Info)}
              <span className="mk-work__text"><span>{titleCase(p.label)}</span><span className="mk-work__about">{p.title}</span></span>
            </NavLink>
          </li>
        ))}
      </ul>
    </li>
  )
}
