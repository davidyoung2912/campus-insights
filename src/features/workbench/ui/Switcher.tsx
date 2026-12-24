import { useEffect, useId, useRef, useState } from 'react'
import { ChevronDown, ChevronUp, LayoutGrid, MapPin } from '../../../shared/ui/icons'
import { DRAWERS, GROUPS, GROUP_TONES, type BenchDrawer, type DrawerInfo } from '../domain/sample'
import { ICONS } from './icons'

/** The top of an open drawer: what its figures relate to, and a Switch button that drops down every drawer, grouped as the picker is. Picking one closes it. */
export function Switcher({ info, onPick }: { info: DrawerInfo; onPick: (drawer: BenchDrawer) => void }) {
  const [open, setOpen] = useState(false)
  const top = useRef<HTMLDivElement>(null)
  const toggle = useRef<HTMLButtonElement>(null)
  const menuId = useId()

  // Escape closes the list and not the panel around it: a listener here runs before the panel's own.
  useEffect(() => {
    const el = top.current
    if (!open || !el) return
    const onKey = (e: KeyboardEvent) => {
      if (e.key !== 'Escape') return
      e.preventDefault()
      e.stopPropagation()
      setOpen(false)
      toggle.current?.focus()
    }
    el.addEventListener('keydown', onKey)
    return () => el.removeEventListener('keydown', onKey)
  }, [open])

  // Picking the drawer already open changes nothing, so the list closes itself.
  const pick = (drawer: BenchDrawer) => { setOpen(false); onPick(drawer) }
  const Chevron = open ? ChevronUp : ChevronDown

  return (
    <div ref={top} className="wb-top">
      <div className="wb-bar-row">
        <p className="wb-scope"><MapPin aria-hidden="true" />{info.scope}</p>
        <button ref={toggle} type="button" className="chip wb-switch" aria-expanded={open} aria-controls={menuId} onClick={() => setOpen(!open)}>
          <LayoutGrid aria-hidden="true" className="btn__icon" />Switch<Chevron aria-hidden="true" className="wb-switch__chevron" />
        </button>
      </div>
      {open && (
        <nav id={menuId} className="wb-menu" aria-label="Drawers">
          {GROUPS.map((group) => (
            <div key={group} className={`wb-section wb--${GROUP_TONES[group]}`}>
              <h3 className="wb-section__title">{group}</h3>
              <div className="wb-menu__items">
                {DRAWERS.filter((d) => d.group === group).map((d) => {
                  const Icon = ICONS[d.id]
                  return <button key={d.id} type="button" className="chip" aria-pressed={d.id === info.id} onClick={() => pick(d.id)}><Icon aria-hidden="true" className="btn__icon" />{d.name}</button>
                })}
              </div>
            </div>
          ))}
        </nav>
      )}
    </div>
  )
}
