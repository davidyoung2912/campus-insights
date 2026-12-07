import { useEffect, useMemo, useReducer, useRef, type ReactNode } from 'react'
import { useLocation, useNavigate } from 'react-router'
import { Button } from '../../ui/Button'
import { X } from '../../ui/icons'
import { NO_LINK, reduceLink } from '../logic/chartLink'
import { tickName } from '../logic/chart'
import { ChartLinkContext, type ChartLinkApi } from './ChartLinkContext'

/** Lets the charts on a page highlight the same category together. A pinned category stays lit until cleared; the notice says so and offers the way out. */
export function ChartLinkProvider({ children }: { children: ReactNode }) {
  const [link, dispatch] = useReducer(reduceLink, NO_LINK)
  // Coming back from Ask Winston: highlight the point he was asked about, once, then clear the router state.
  const location = useLocation()
  const navigate = useNavigate()
  const arrived = useRef(false)
  useEffect(() => {
    const h = (location.state as { highlight?: unknown } | null)?.highlight
    if (arrived.current || typeof h !== 'string' || h.length === 0 || h.length > 120) return
    arrived.current = true
    dispatch({ type: 'pin', label: h })
    navigate(location.pathname, { replace: true, state: null })
  }, [location, navigate])
  const api = useMemo<ChartLinkApi>(() => ({
    link,
    hover: (label) => dispatch({ type: 'hover', label }),
    pin: (label) => dispatch({ type: 'pin', label }),
    clear: () => dispatch({ type: 'clear' }),
  }), [link])
  return (
    <ChartLinkContext.Provider value={api}>
      {link.pinned && link.label && (
        <div className="focus-notice" role="status">
          <span>Highlighting <strong>{tickName(link.label)}</strong> in every chart on this page.</span>
          <Button variant="secondary" icon={X} onClick={api.clear}>Clear highlight</Button>
        </div>
      )}
      {children}
    </ChartLinkContext.Provider>
  )
}
