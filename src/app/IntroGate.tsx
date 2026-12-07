import type { ReactNode } from 'react'
import { Navigate } from 'react-router'
import { personaIntroFor } from '../features/persona/domain/personaIntros'
import { personaIntroSeen } from '../shared/welcome/personaIntro'
import { useWorkspace } from '../shared/workspace/useWorkspace'

/**
 * Wraps Home. The first time a persona signs in on this device it sends them to their introduction (`/welcome`) first; afterwards, or for a persona
 * with no introduction, or if the workspace cannot load, it shows Home. While the workspace loads it shows Home too, which draws its own header and loading card. Reset Demonstration clears the flag. A convenience only: nothing here is a permission.
 */
export function IntroGate({ children }: { children: ReactNode }) {
  const { activePersona } = useWorkspace()
  if (activePersona && personaIntroFor(activePersona) && !personaIntroSeen(activePersona)) return <Navigate to="/welcome" replace />
  return <>{children}</>
}
