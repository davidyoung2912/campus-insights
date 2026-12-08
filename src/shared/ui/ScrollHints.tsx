import { useEffect, useRef, useState } from 'react'
import { ChevronDown, ChevronUp } from './icons'
import { hintsFor, NO_HINTS, type Hints } from './scrollHintRules'

/**
 * Small bouncing arrows at the top and bottom centre of whatever is scrolling (the page, or an open dialog's body), shown only while there is more to
 * reach in that direction, and a Top button at the lower right once the page is well down. A dialog gets no Top button: it would sit over the form's own buttons. Mounted once for the whole app. The arrows are decorative
 * and ignore the pointer; Top is a real button, so it works by keyboard, and it returns focus to the page so a keyboard user is not left behind.
 */
interface Placement { hints: Hints; cx: number; top: number; bottom: number; right: number; toTopBottom: number }
const OFF: Placement = { hints: NO_HINTS, cx: 0, top: 0, bottom: 0, right: 0, toTopBottom: 0 }
const EDGE = 10
const same = (a: Placement, b: Placement) => a.hints.up === b.hints.up && a.hints.down === b.hints.down && a.hints.top === b.hints.top
  && Math.abs(a.cx - b.cx) < 1 && Math.abs(a.top - b.top) < 1 && Math.abs(a.bottom - b.bottom) < 1 && Math.abs(a.right - b.right) < 1 && Math.abs(a.toTopBottom - b.toTopBottom) < 1

const reducedMotion = () => document.documentElement.getAttribute('data-motion') === 'reduced' || (typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches)

function measure(): Placement {
  const vw = window.innerWidth
  const vh = window.innerHeight
  // A modal dialog only: the docked panel (Winston, Tools) sits beside the page, which keeps its own hints.
  const body = document.querySelector<HTMLElement>('.dialog .dialog__body')
  if (body) {
    // A dialog is open: it takes the arrows, and the page behind it gets none.
    const hints = hintsFor({ scrollTop: body.scrollTop, clientHeight: body.clientHeight, scrollHeight: body.scrollHeight })
    const r = body.getBoundingClientRect()
    return { hints: { ...hints, top: false }, cx: (r.left + r.right) / 2, top: r.top + EDGE, bottom: r.bottom - EDGE, right: 0, toTopBottom: 0 }
  }
  const se = document.scrollingElement ?? document.documentElement
  const hints = hintsFor({ scrollTop: window.scrollY, clientHeight: window.innerHeight, scrollHeight: se.scrollHeight })
  // Keep clear of what is pinned to the top (the top bar and context bar, or the About nav) and to the bottom (the phone tab bar).
  let top = 0
  for (const el of document.querySelectorAll<HTMLElement>('.shell__top, .mk-nav')) {
    const r = el.getBoundingClientRect()
    if (r.bottom > top && r.top < 8) top = r.bottom
  }
  let bottom = vh
  const tabs = document.querySelector<HTMLElement>('.tabs')
  if (tabs && getComputedStyle(tabs).position === 'fixed') {
    const r = tabs.getBoundingClientRect()
    if (r.top > vh / 2 && r.width > 0) bottom = r.top
  }
  const main = document.querySelector<HTMLElement>('.shell__main')
  const mr = main?.getBoundingClientRect()
  const cx = mr && mr.width > 0 ? (mr.left + mr.right) / 2 : vw / 2
  // Measured from the page's own right edge, so the button stays clear of a docked panel.
  const right = mr && mr.width > 0 ? vw - mr.right + 14 : 14
  return { hints, cx, top: top + EDGE, bottom: bottom - EDGE, right, toTopBottom: vh - bottom + 14 }
}

export function ScrollHints() {
  const [p, setP] = useState<Placement>(OFF)
  const last = useRef<Placement>(OFF)
  useEffect(() => {
    let raf = 0
    const run = () => {
      raf = 0
      const next = measure()
      if (!same(last.current, next)) { last.current = next; setP(next) }
    }
    const req = () => { if (!raf) raf = requestAnimationFrame(run) }
    document.addEventListener('scroll', req, true)
    window.addEventListener('resize', req)
    const timer = window.setInterval(req, 400) // content arriving, a dialog opening and route changes do not scroll, so they are caught here
    req()
    return () => { document.removeEventListener('scroll', req, true); window.removeEventListener('resize', req); window.clearInterval(timer); if (raf) cancelAnimationFrame(raf) }
  }, [])

  const toTop = () => {
    const behavior = reducedMotion() ? 'auto' : 'smooth'
    window.scrollTo({ top: 0, behavior })
    document.getElementById('main')?.focus({ preventScroll: true })
  }

  return (
    <div className="no-print">
      {p.hints.up && <span className="scroll-hint scroll-hint--up" aria-hidden="true" style={{ left: p.cx, top: p.top }}><ChevronUp /></span>}
      {p.hints.down && <span className="scroll-hint scroll-hint--down" aria-hidden="true" style={{ left: p.cx, top: p.bottom }}><ChevronDown /></span>}
      {p.hints.top && (
        <button type="button" className="btn btn--primary to-top" aria-label="Back to top" style={{ right: p.right, bottom: p.toTopBottom }} onClick={toTop}>
          <ChevronUp aria-hidden="true" className="btn__icon" /> Top
        </button>
      )}
    </div>
  )
}
