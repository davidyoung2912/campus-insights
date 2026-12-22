import { createContext, useContext } from 'react'
import type { ConstituentMeData } from '../../../shared/api/types'
import type { AppDef, ProfileDef } from '../domain/apps'

/**
 * What a Campus app's pages know: the app, the profile they are drawn for, whether a real account is signed in, and the server's answer for it (the relationship and the tabs it reaches).
 * Signed out, only an app that opens to everyone (Campus Leasing) has a profile: the visitor.
 */
export interface ConstituentValue { app: AppDef; profile: ProfileDef; signedIn: boolean; preview?: boolean; me?: ConstituentMeData }

export const ConstituentContext = createContext<ConstituentValue | null>(null)

export function useConstituent(): ConstituentValue {
  const v = useContext(ConstituentContext)
  if (!v) throw new Error('useConstituent outside a constituent app')
  return v
}
