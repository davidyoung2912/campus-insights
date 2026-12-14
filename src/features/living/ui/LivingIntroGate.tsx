import type { ReactNode } from 'react'
import { Navigate } from 'react-router'
import { livingIntroSeen } from '../../../shared/welcome/livingIntro'
import { livingIntroFor } from '../../../shared/living/livingIntros'
import { useLiving } from '../hooks/livingContext'

/**
 * Wraps Living Home. The first time a lease phase is open on this device it sends the resident to that phase's introduction (`/living/welcome`); afterwards, or while
 * the record loads, or if it cannot, it shows Home. A resident who moves on therefore sees the next phase's introduction once. A convenience only: nothing here is a permission.
 */
export function LivingIntroGate({ children }: { children: ReactNode }) {
  const { me } = useLiving()
  if (me && livingIntroFor(me.stage.code) && !livingIntroSeen(me.stage.code)) return <Navigate to="/living/welcome" replace />
  return <>{children}</>
}
