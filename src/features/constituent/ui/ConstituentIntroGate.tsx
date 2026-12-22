import type { ReactNode } from 'react'
import { Navigate } from 'react-router'
import { constituentIntroSeen } from '../../../shared/welcome/constituentIntro'
import { appBase } from '../domain/apps'
import { useConstituent } from '../hooks/constituentContext'

/**
 * Wraps an app's Home. The first time a signed-in person opens it on this device it sends them to the introduction for their relationship; afterwards it shows Home. A visitor of an app
 * that opens to everyone (nobody signed in) gets the visitor introduction once, the same way. A convenience only: nothing here is a permission.
 */
export function ConstituentIntroGate({ children }: { children: ReactNode }) {
  const { app, profile, signedIn, preview } = useConstituent()
  if ((signedIn || preview || app.publicEntry) && !constituentIntroSeen(app.id, profile.code)) return <Navigate to={`${appBase(app)}/welcome`} replace />
  return <>{children}</>
}
