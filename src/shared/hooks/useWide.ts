import { useSyncExternalStore } from 'react'

/** The desktop breakpoint of the app frame (the left rail appears here); keep in step with layout.css. */
export const WIDE_QUERY = '(min-width: 1024px)'

const subscribe = (cb: () => void): (() => void) => {
  const m = window.matchMedia(WIDE_QUERY)
  m.addEventListener('change', cb)
  return () => m.removeEventListener('change', cb)
}

export const useWide = (): boolean => useSyncExternalStore(subscribe, () => window.matchMedia(WIDE_QUERY).matches, () => false)
