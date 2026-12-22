import { useEffect } from 'react'
import { useLocation, useNavigate } from 'react-router'
import { reconcile } from '../context/contextModel'
import { useWorkspace } from '../workspace/useWorkspace'
import { incomingContext } from './shareRoutes'

/**
 * Applies the context a sent link asks for to the context bar, within the reader's own choices, then takes it out of the address.
 * Returns true when part of it is outside the reader's access, so the shell can say the page shows their own.
 */
export function useIncomingShare(): { outside: boolean; dismiss: () => void } {
  const { pathname, search, state } = useLocation()
  const navigate = useNavigate()
  const { selection, filters, setSelection } = useWorkspace()
  useEffect(() => {
    if (!selection || !filters) return
    const found = incomingContext(pathname, search)
    if (!found) return
    const next = reconcile({ ...selection, ...found.context }, filters)
    const refused = (Object.keys(found.context) as (keyof typeof found.context)[]).some((k) => next[k] !== found.context[k])
    setSelection(next)
    void navigate(found.rest, { replace: true, state: { sentOutside: refused } })
  }, [pathname, search, selection, filters, setSelection, navigate])
  return {
    outside: (state as { sentOutside?: boolean } | null)?.sentOutside === true,
    dismiss: () => void navigate(`${pathname}${search}`, { replace: true, state: null }),
  }
}
