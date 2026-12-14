import { useEffect, useRef, useState, type RefObject } from 'react'
import { useLocation, useNavigationType } from 'react-router'
import { sessionStore } from '../data/deviceStorage'
import { canReach, rememberScroll, scrollTarget, staysOnPage } from './scrollMemory'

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
    const frame = requestAnimationFrame(() => {
      shownPath.current = location.pathname
      main.current?.focus({ preventScroll: true })
      const heading = main.current?.querySelector('h1')?.textContent?.trim()
      document.title = heading ? `${heading} · ${appName}` : appName
      setAnnounce(heading ? `${heading} page` : '')
      // A list that is still loading may not be tall enough yet; Back then opens as far down as it can.
      window.scrollTo(0, canReach(y, document.documentElement.scrollHeight, window.innerHeight) ? y : Math.max(0, document.documentElement.scrollHeight - window.innerHeight))
    })
    return () => cancelAnimationFrame(frame)
  }, [location.key, location.pathname, navType, main, appName])

  useEffect(() => {
    const store = sessionStore()
    let timer = 0
    const onScroll = () => { window.clearTimeout(timer); timer = window.setTimeout(() => rememberScroll(store, location.key, window.scrollY), 150) }
    window.addEventListener('scroll', onScroll, { passive: true })
    return () => { window.removeEventListener('scroll', onScroll); window.clearTimeout(timer); rememberScroll(store, location.key, window.scrollY) }
  }, [location.key])

  return announce
}
