import { useEffect, useRef, useState, type RefObject } from 'react'
import { useLocation, useNavigationType } from 'react-router'
import { sessionStore } from '../data/deviceStorage'
import { barScrollTop, canReach, keepsSubNav, rememberScroll, scrollTarget, staysOnPage } from './scrollMemory'

/** How long to wait for the content under a button row to arrive and make the page tall enough. */
const SETTLE_MS = 3000

/** Scrolls the page's button row to the top, trying again as the content below it loads. Returns a stop function; the person scrolling stops it too. */
function showSubNav(main: HTMLElement): () => void {
  let observer: ResizeObserver | undefined
  let timer = 0
  const stop = () => {
    observer?.disconnect()
    window.clearTimeout(timer)
    for (const type of ['wheel', 'touchstart', 'keydown'] as const) window.removeEventListener(type, stop)
  }
  const place = () => {
    const bar = main.querySelector('.subnav')
    if (!bar) return
    const y = barScrollTop(bar.getBoundingClientRect().top, window.scrollY, document.querySelector<HTMLElement>('.shell__top')?.offsetHeight ?? 0)
    window.scrollTo(0, y)
    if (canReach(y, document.documentElement.scrollHeight, window.innerHeight)) stop()
  }
  for (const type of ['wheel', 'touchstart', 'keydown'] as const) window.addEventListener(type, stop, { passive: true })
  if (typeof ResizeObserver !== 'undefined') { observer = new ResizeObserver(place); observer.observe(main) }
  timer = window.setTimeout(stop, SETTLE_MS)
  place()
  return stop
}

/**
 * What both app frames do on a route change: move focus to the page, name it for the browser tab and screen readers, and restore or reset the scroll position.
 * Returns the text for the frame's polite live region. `appName` is the product's name for the browser tab title.
 */
export function useRouteFocus(main: RefObject<HTMLElement | null>, appName: string): string {
  const location = useLocation()
  const navType = useNavigationType()
  const shownPath = useRef<string | null>(null)
  const [announce, setAnnounce] = useState('')

  useEffect(() => {
    const store = sessionStore()
    if (staysOnPage(shownPath.current, location.pathname, navType)) {
      rememberScroll(store, location.key, window.scrollY)
      return
    }
    const y = scrollTarget(store, location.key, navType)
    const toSubNav = navType !== 'POP' && keepsSubNav(location.state)
    let stopSettling: (() => void) | undefined
    const frame = requestAnimationFrame(() => {
      shownPath.current = location.pathname
      main.current?.focus({ preventScroll: true })
      const heading = main.current?.querySelector('h1')?.textContent?.trim()
      document.title = heading ? `${heading} · ${appName}` : appName
      setAnnounce(heading ? `${heading} page` : '')
      // A list that is still loading may not be tall enough yet; Back then opens as far down as it can.
      if (toSubNav && main.current?.querySelector('.subnav')) stopSettling = showSubNav(main.current)
      else window.scrollTo(0, canReach(y, document.documentElement.scrollHeight, window.innerHeight) ? y : Math.max(0, document.documentElement.scrollHeight - window.innerHeight))
    })
    return () => { cancelAnimationFrame(frame); stopSettling?.() }
  }, [location.key, location.pathname, location.state, navType, main, appName])

  useEffect(() => {
    const store = sessionStore()
    let timer = 0
    const onScroll = () => { window.clearTimeout(timer); timer = window.setTimeout(() => rememberScroll(store, location.key, window.scrollY), 150) }
    window.addEventListener('scroll', onScroll, { passive: true })
    return () => { window.removeEventListener('scroll', onScroll); window.clearTimeout(timer); rememberScroll(store, location.key, window.scrollY) }
  }, [location.key])

  return announce
}
