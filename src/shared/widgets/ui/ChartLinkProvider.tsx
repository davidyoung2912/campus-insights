import { useMemo, useReducer, type ReactNode } from 'react'
import { Button } from '../../ui/Button'
import { X } from '../../ui/icons'
import { NO_LINK, reduceLink } from '../logic/chartLink'
import { tickName } from '../logic/chart'
import { ChartLinkContext, type ChartLinkApi } from './ChartLinkContext'

/** Lets the charts on a page highlight the same category together. A pinned category stays lit until cleared; the notice says so and offers the way out. */
export function ChartLinkProvider({ children }: { children: ReactNode }) {
  const [link, dispatch] = useReducer(reduceLink, NO_LINK)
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
