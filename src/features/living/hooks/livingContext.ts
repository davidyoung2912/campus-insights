import { createContext, useContext } from 'react'
import type { KeyOwner } from '../../../shared/api/queryKeys'
import type { Envelope, LivingMeData } from '../../../shared/api/types'

export interface LivingValue {
  owner: KeyOwner
  /** The resident's own record: who, which lease phase, the navigation for it. Undefined until the server answers. */
  me: LivingMeData | undefined
  status: 'pending' | 'error' | 'success'
  refetch: () => void
  /** Takes a fresh `/living/me` answer (after the demonstration moves the resident on) so the frame redraws at once. */
  apply: (answer: Envelope<LivingMeData>) => void
}

export const LivingContext = createContext<LivingValue | null>(null)

/** The resident's record and navigation. Only valid under `LivingProvider`. */
export function useLiving(): LivingValue {
  const v = useContext(LivingContext)
  if (!v) throw new Error('useLiving needs LivingProvider')
  return v
}
