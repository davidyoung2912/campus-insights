import { useMemo, useState, type ReactNode } from 'react'
import { VisualLinkContext } from './context'

/** Put around a page's pictures so that they light up the same item together. */
export function VisualLinkProvider({ children }: { children: ReactNode }) {
  const [key, setKey] = useState<string | null>(null)
  const value = useMemo(() => ({ key, setKey }), [key])
  return <VisualLinkContext value={value}>{children}</VisualLinkContext>
}
