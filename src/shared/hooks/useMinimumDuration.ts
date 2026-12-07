import { useEffect, useRef, useState } from 'react'
import { holdRemaining, MIN_PAGE_LOADING_MS } from '../design/loading'

/**
 * Keeps a loading state true for at least `ms` once it has started, even if the data arrives sooner, so a fast load shows a steady loading screen
 * instead of a flash. Returns true while `active` is true, and for the rest of the minimum after it turns false.
 */
export function useMinimumDuration(active: boolean, ms: number = MIN_PAGE_LOADING_MS): boolean {
  const [held, setHeld] = useState(active)
  const since = useRef<number | null>(null)
  // Remembering that a load is under way is a change of state caused by a prop, so it is made while rendering rather than in an effect.
  if (active && !held) setHeld(true)
  useEffect(() => { if (active) since.current = performance.now() }, [active])
  useEffect(() => {
    if (active || !held) return
    const timer = window.setTimeout(() => setHeld(false), holdRemaining(since.current ?? 0, performance.now(), ms))
    return () => window.clearTimeout(timer)
  }, [active, held, ms])
  return active || held
}
