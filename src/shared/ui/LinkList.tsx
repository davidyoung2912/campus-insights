import { createElement, useLayoutEffect, useRef, useState, type ReactNode } from 'react'
import { Link } from 'react-router'
import { deviceStore } from '../data/deviceStorage'
import { Pin, type LucideIcon } from './icons'
import { orderPinned, parseLinkPins, togglePin } from './pinnedLinks'

export interface LinkItem {
  /** Stable code: what a pin remembers. */
  code: string
  to: string
  label: string
  /** What the person can do there. Shown under the link on a phone and in the hover card on a wide screen. */
  text: string
  icon: LucideIcon
  state?: unknown
  badge?: ReactNode
}

const pinKey = (listKey: string) => `link-pins:${listKey}`

/** The pins for one list, kept on this device. */
function usePins(listKey: string) {
  const [pins, setPins] = useState<string[]>(() => parseLinkPins(deviceStore()?.getItem(pinKey(listKey)) ?? null))
  const toggle = (code: string) => {
    const next = togglePin(pins, code)
    setPins(next)
    try { deviceStore()?.setItem(pinKey(listKey), JSON.stringify(next)) } catch { /* a blocked store only means the pin is not remembered */ }
  }
  return { pins, toggle }
}

/**
 * A list of page links: an icon and the title as a link, a pin at the right and what the page is for beneath. On a wide screen with a pointer the description opens
 * as a card under the row on hover or keyboard focus (it never follows the pointer, stays while the pointer is on it and Escape closes it); everywhere else it is
 * printed under the link. A pinned link moves to the top, remembered on this device. `listKey` names the list for that memory.
 */
export function LinkList({ items, listKey, label }: { items: readonly (LinkItem | null | false | undefined)[]; listKey: string; label: string }) {
  const { pins, toggle } = usePins(listKey)
  const shown = orderPinned(items.filter((i): i is LinkItem => !!i), pins)
  if (shown.length === 0) return null
  return (
    <ul className="link-list page-links" aria-label={label}>
      {shown.map((item) => <Row key={item.code} item={item} pinned={pins.includes(item.code)} onPin={() => toggle(item.code)} />)}
    </ul>
  )
}

function Row({ item, pinned, onPin }: { item: LinkItem; pinned: boolean; onPin: () => void }) {
  const [open, setOpen] = useState(false)
  const card = useRef<HTMLDivElement>(null)
  const row = useRef<HTMLLIElement>(null)
  const [above, setAbove] = useState(false)
  // A card that would run off the bottom of the screen (the last rows of a page) opens above its row instead. The page never scrolls, so nothing moves under the pointer.
  useLayoutEffect(() => {
    if (!open || !card.current || !row.current) { setAbove(false); return }
    const r = row.current.getBoundingClientRect()
    const h = card.current.offsetHeight
    setAbove(r.bottom + h + 16 > window.innerHeight && r.top - h - 16 > 0)
  }, [open])
  const wide = typeof window !== 'undefined' && !!window.matchMedia?.('(min-width: 1024px) and (hover: hover)').matches
  const show = () => { if (wide) setOpen(true) }
  const icon = (size: number) => createElement(item.icon, { 'aria-hidden': true, focusable: 'false', className: 'page-links__icon', size })
  return (
    // oxlint-disable-next-line jsx-a11y/no-noninteractive-element-interactions -- the card is an extra that opens on focus as well as hover and closes on Escape; the link and its description stay in the page
    <li ref={row} className="page-links__row" onMouseEnter={show} onMouseLeave={() => setOpen(false)} onFocus={show} onBlur={(e) => { if (!e.currentTarget.contains(e.relatedTarget)) setOpen(false) }} onKeyDown={(e) => { if (e.key === 'Escape' && open) { setOpen(false); e.stopPropagation() } }}>
      <button type="button" className="page-links__pin" aria-pressed={pinned} aria-label={`Pin ${item.label} to the top`} onClick={onPin}><Pin size={16} aria-hidden="true" /></button>
      <Link to={item.to} state={item.state}>{icon(20)}{item.label}{item.badge}</Link>
      <span className="page-links__text">{item.text}</span>
      {open && (
        <div ref={card} className={`page-links__card${above ? ' page-links__card--above' : ''}`} aria-hidden="true">
          <span className="page-links__card-icon">{icon(32)}</span>
          <strong>{item.label}</strong>
          <span>{item.text}</span>
        </div>
      )}
    </li>
  )
}
