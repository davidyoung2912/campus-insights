import { useContext } from 'react'
import { Navigate, Route, Routes, useLocation } from 'react-router'
import { TeamExploreContext } from '../../../shared/datascope/teamExplore'
import { getConstituentMe, getLeasingTeamMe } from '../../../shared/api/constituentEndpoints'
import { useSession } from '../../../shared/auth/useSession'
import { previewKey, useChosenPersona } from '../../../shared/constituent/personaChoice'
import { previewApp } from '../../../domain/constituentApps/preview/apps'
import { previewPersonas } from '../../../domain/constituentApps/preview/personas'
import { isExtension, PRODUCTS, productForDomain, type AppId, type ConstituentId, type ExtensionId } from '../../../shared/product/product'
import { useProduct } from '../../../shared/product/useProduct'
import { APPS, defaultProfile, findProfile } from '../domain/apps'
import { EXTENDED_APPS } from '../../../domain/constituentApps'
import { ALL_APPS } from '../domain/allApps'
import { ProposedSignIn } from './ProposedSignIn'
import { ConstituentContext } from '../hooks/constituentContext'
import { ConstituentShell } from '../shell/ConstituentShell'
import { ConstituentSignIn } from './ConstituentSignIn'
import { SignedInFrame } from './ConstituentFrame'
import { PAGE_ROUTES } from './pageRoutes'
import FamilyInvite from './FamilyInvite'
import LeasingInvite from './LeasingInvite'
import LeasingLanding from './LeasingLanding'
import { pagesOf } from '../../../shared/ui/onDemand'

const teamCoordination = pagesOf(() => import('./TeamCoordination'))
const TeamAnnouncements = teamCoordination('TeamAnnouncements')
const TeamHeadsUps = teamCoordination('TeamHeadsUps')

import '../../../styles/constituent.css'

/**
 * The frame is shown for a signed-in account of this app (the server's relationship decides the tabs), or, in an app that opens to everyone, for the visitor. An account of another
 * product is sent to its own home, and anyone else to the app's sign-in. Convenience only: the server refuses the other apps' endpoints.
 */
function Frame({ id }: { id: ConstituentId }) {
  const app = APPS[id]
  const session = useSession()
  if (session) {
    const own = productForDomain(session.user.accessDomain)
    if (own !== id) return <Navigate to={PRODUCTS[own].homePath} replace />
    return <SignedInFrame app={app} userId={session.user.userId} load={session.user.accessDomain === 'LEASING_STAFF' ? getLeasingTeamMe : (signal) => getConstituentMe(id, undefined, signal)} />
  }
  const visitor = defaultProfile(app)
  if (!visitor) return <Navigate to={PRODUCTS[id].signInPath} replace />
  return (
    <ConstituentContext.Provider value={{ app, profile: visitor, signedIn: false }}>
      <ConstituentShell />
    </ConstituentContext.Provider>
  )
}

/** A proposed app has no accounts: the persona chosen on its sign-in page draws the frame, and without one the sign-in page is shown. */
function PreviewFrame({ id }: { id: ExtensionId }) {
  const app = EXTENDED_APPS[id]
  const profile = findProfile(app, useChosenPersona(id))
  if (!profile) return <Navigate to={PRODUCTS[id].signInPath} replace />
  return (
    <ConstituentContext.Provider value={{ app, profile, signedIn: false, preview: true }}>
      <ConstituentShell />
    </ConstituentContext.Provider>
  )
}

/** A persona with no account yet, at /<app>/preview: the one chosen on the sign-in page, with its own menu and placeholder pages. */
function PreviewPersona({ id }: { id: string }) {
  const code = useChosenPersona(previewKey(id))
  const persona = previewPersonas(id).find((p) => p.code === code)
  if (!persona) return <Navigate to={`/${id}/sign-in`} replace />
  const app = previewApp(persona)
  return (
    <Routes>
      <Route element={<ConstituentContext.Provider value={{ app, profile: app.profiles[0]!, signedIn: false, preview: true }}><ConstituentShell /></ConstituentContext.Provider>}>
        {PAGE_ROUTES}
      </Route>
    </Routes>
  )
}

/**
 * One lazy chunk for Campus Family, Crew, Leasing and Connect and the five proposed apps, mounted at /<id>/* (app/PreviewProductRoutes.tsx). The app comes from the address, so one component serves all
 * of them. The pages are still placeholders (docs/campus-ecosystem-plan.md); the sign-in and the relationship behind them are real.
 */
export default function ConstituentApp() {
  const id = useProduct().id as AppId
  const { pathname } = useLocation()
  const explore = useContext(TeamExploreContext)
  // Campus Living has no constituent app of its own: only its preview personas are drawn by this frame.
  if (pathname.split('/')[2] === 'preview') return <PreviewPersona id={id} />
  const app = ALL_APPS[id]
  return (
    <Routes>
      <Route path="sign-in" element={isExtension(id) ? <ProposedSignIn app={app} /> : <ConstituentSignIn app={app} />} />
      {id === 'family' && <Route path="invite/:token" element={<FamilyInvite />} />}
      {id === 'leasing' && <Route path="invite/:token" element={<LeasingInvite />} />}
      {id === 'leasing' && <Route path="landing/:code" element={<LeasingLanding />} />}
      <Route element={isExtension(id) ? <PreviewFrame id={id} /> : <Frame id={id} />}>
        {id === 'leasing' && <Route path="team/announcements" element={<TeamAnnouncements base="/leasing/team" />} />}
        {id === 'leasing' && <Route path="team/heads-ups" element={<TeamHeadsUps base="/leasing/team" />} />}
        {id === 'leasing' && <Route path="team/explore" element={explore.leasing} />}
        {(id === 'crew' || id === 'connect') && <Route path="explore" element={explore[id]} />}
        {PAGE_ROUTES}
      </Route>
    </Routes>
  )
}
