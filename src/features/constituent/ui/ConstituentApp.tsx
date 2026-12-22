import { Navigate, Route, Routes, useLocation, useNavigate } from 'react-router'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { getConstituentMe } from '../../../shared/api/constituentEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { authProvider } from '../../../shared/auth/instance'
import { useSession } from '../../../shared/auth/useSession'
import { previewKey, useChosenPersona } from '../../../shared/constituent/personaChoice'
import { previewApp } from '../../../domain/constituentApps/preview/apps'
import { previewPersonas } from '../../../domain/constituentApps/preview/personas'
import { isExtension, PRODUCTS, productForDomain, type AppId, type ConstituentId, type ExtensionId } from '../../../shared/product/product'
import { useProduct } from '../../../shared/product/useProduct'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { LogOut, RotateCcw } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { Splash } from '../../../shared/ui/Splash'
import { APPS, defaultProfile, findProfile, profileFromServer, type AppDef } from '../domain/apps'
import { EXTENDED_APPS } from '../../../domain/constituentApps'
import { ALL_APPS } from '../domain/allApps'
import { ProposedSignIn } from './ProposedSignIn'
import { ConstituentContext } from '../hooks/constituentContext'
import { ConstituentShell } from '../shell/ConstituentShell'
import '../../../styles/constituent.css'
import ConstituentHome from './ConstituentHome'
import { ConstituentIntroGate } from './ConstituentIntroGate'
import ConstituentWelcome from './ConstituentWelcome'
import ConstituentMe from './ConstituentMe'
import ConstituentSections from './ConstituentSections'
import ConstituentSettings from './ConstituentSettings'
import { ConstituentSignIn } from './ConstituentSignIn'
import ConstituentTabPage from './ConstituentTabPage'
import FamilyInvite from './FamilyInvite'

/** Loads the signed-in person's own relationship (`GET /<app>/me`) and draws the frame for it. It mounts only for an account of this app, so it is gone at sign-out. */
function SignedInFrame({ app, userId }: { app: AppDef; userId: string }) {
  const queryClient = useQueryClient()
  const me = useQuery({ queryKey: queryKeys.constituent({ userId, persona: null }, app.id), queryFn: ({ signal }) => getConstituentMe(app.id as ConstituentId, undefined, signal) })
  const navigate = useNavigate()
  const signOut = async () => { await authProvider.signOut(); queryClient.clear(); void navigate(PRODUCTS[app.id].signInPath) }
  if (me.status === 'pending') return <Splash label={`Opening ${PRODUCTS[app.id].name}`} product={app.id} />
  const data = me.data?.data
  const profile = data ? profileFromServer(app, data.relationship.code, data.tabs, data.pageAccess) : undefined
  if (!data || !profile) {
    return (
      <main className="page" id="main" tabIndex={-1}>
        <Banner kind="warning" title="Your account could not load" action={<><Button icon={RotateCcw} variant="secondary" onClick={() => void me.refetch()}>Try again</Button> <Button icon={LogOut} variant="secondary" onClick={() => void signOut()}>Sign out</Button></>}>
          <p>{data ? 'This relationship is not set up in the app yet.' : 'The server could not be reached. Try again in a moment.'}</p>
        </Banner>
      </main>
    )
  }
  return (
    <ConstituentContext.Provider value={{ app, profile, signedIn: true, me: data }}>
      <ConstituentShell />
    </ConstituentContext.Provider>
  )
}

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
    return <SignedInFrame app={app} userId={session.user.userId} />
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

/** The pages every frame draws, relative to the app's base address. */
const PAGE_ROUTES = (
  <>
    <Route index element={<ConstituentIntroGate><ConstituentHome /></ConstituentIntroGate>} />
    <Route path="welcome" element={<ConstituentWelcome />} />
    <Route path="me" element={<ConstituentMe />} />
    <Route path="me/settings" element={<ConstituentSettings />} />
    <Route path="me/sections" element={<ConstituentSections />} />
    <Route path=":tab" element={<ConstituentTabPage />} />
    <Route path=":tab/:page" element={<ConstituentTabPage />} />
    <Route path="*" element={<NotFound />} />
  </>
)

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
  // Campus Living has no constituent app of its own: only its preview personas are drawn by this frame.
  if (pathname.split('/')[2] === 'preview') return <PreviewPersona id={id} />
  const app = ALL_APPS[id]
  return (
    <Routes>
      <Route path="sign-in" element={isExtension(id) ? <ProposedSignIn app={app} /> : <ConstituentSignIn app={app} />} />
      {id === 'family' && <Route path="invite/:token" element={<FamilyInvite />} />}
      <Route element={isExtension(id) ? <PreviewFrame id={id} /> : <Frame id={id} />}>
        {PAGE_ROUTES}
      </Route>
    </Routes>
  )
}
