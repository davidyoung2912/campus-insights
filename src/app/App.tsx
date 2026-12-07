import { useEffect, useState } from 'react'
import { QueryClientProvider } from '@tanstack/react-query'
import { BrowserRouter, Route, Routes } from 'react-router'
import { authProvider } from '../shared/auth/instance'
import { useSession } from '../shared/auth/useSession'
import { createQueryClient } from '../shared/api/queryClient'
import { WorkspaceProvider } from '../shared/workspace/WorkspaceProvider'
import { NotFound } from '../shared/ui/NotFound'
import { SignInScreen } from '../shared/ui/SignInScreen'
import { PageLoading } from '../shared/ui/Skeleton'
import { About, Analysis, DataHealth, Governance, Reference, Access, PropertyStructure, SearchPage, Meetings, Assistant, Asset, Development, Facilities, Investor, Legal, Partnerships, Finance, FinanceProperty, Marketing, Procurement, Home, Me, MeSettings, Performance, Property, Reports, WidgetGallery, Work, WorkAction, WorkException } from './screens'
import { Shell } from './shell/Shell'

const queryClient = createQueryClient()

/** Whatever ends a session (sign-out, an expired refresh, another tab) also empties the cache, so the next person never sees the last one's data. */
authProvider.subscribe(() => { if (!authProvider.current()) queryClient.clear() })

/**
 * The root. The session is restored through the refresh cookie before anything is drawn, then the sign-in page or the app shows. Route guards
 * are for convenience only: every API call is authorised by the server.
 */
export default function App() {
  const [restored, setRestored] = useState(false)
  useEffect(() => { void authProvider.restore().finally(() => setRestored(true)) }, [])
  const session = useSession()
  if (!restored) return <PageLoading label="Restoring your session" />
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        {session ? (
        <WorkspaceProvider key={session.user.userId} userId={session.user.userId}>
            <Routes>
              <Route element={<Shell />}>
                <Route index element={<Home />} />
                <Route path="performance" element={<Performance />} />
                <Route path="performance/properties/:propertyId" element={<Property />} />
                <Route path="performance/properties/:propertyId/structure" element={<PropertyStructure />} />
                <Route path="finance" element={<Finance />} />
                <Route path="finance/properties/:propertyId" element={<FinanceProperty />} />
                <Route path="facilities" element={<Facilities />} />
                <Route path="procurement" element={<Procurement />} />
                <Route path="marketing" element={<Marketing />} />
                <Route path="asset" element={<Asset />} />
                <Route path="development" element={<Development />} />
                <Route path="partnerships" element={<Partnerships />} />
                <Route path="investor" element={<Investor />} />
                <Route path="legal" element={<Legal />} />
                <Route path="work" element={<Work />} />
                <Route path="work/actions/:actionId" element={<WorkAction />} />
                <Route path="work/exceptions/:exceptionId" element={<WorkException />} />
                <Route path="analysis" element={<Analysis />} />
                <Route path="me/assistant" element={<Assistant />} />
                <Route path="me/data-health" element={<DataHealth />} />
                <Route path="search" element={<SearchPage />} />
                <Route path="me/meetings" element={<Meetings />} />
                <Route path="me/access" element={<Access />} />
                <Route path="me/governance" element={<Governance />} />
                <Route path="me/glossary" element={<Reference />} />
                <Route path="about" element={<About />} />
                {WidgetGallery && <Route path="dev/widgets" element={<WidgetGallery />} />}
                <Route path="me" element={<Me />} />
                <Route path="me/settings" element={<MeSettings />} />
                <Route path="me/reports" element={<Reports />} />
                <Route path="*" element={<NotFound />} />
              </Route>
            </Routes>
        </WorkspaceProvider>
        ) : (
          // Signed out there is no shell: the About page stands alone, and its Back button returns to the sign-in page.
          <Routes>
            <Route path="about" element={<main className="page-public" id="main"><About /></main>} />
            <Route path="*" element={<SignInScreen />} />
          </Routes>
        )}
      </BrowserRouter>
    </QueryClientProvider>
  )
}
