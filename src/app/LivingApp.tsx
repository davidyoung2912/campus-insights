import { Navigate, Route, Routes } from 'react-router'
import { useSession } from '../shared/auth/useSession'
import { NotFound } from '../shared/ui/NotFound'
import { PreviewProductRoutes } from './PreviewProductRoutes'
import { ProductRedirect } from './ProductRedirect'
import { About, LivingAbout, LivingFamilyAccess, LivingPersonaApp, LivingHome, LivingMe, LivingNotifications, LivingRoot, LivingSections, LivingSettings, LivingTabPage, LivingTouchpoint, LivingUpdates, LivingWelcome, LivingWords, LivingRecords, LivingPrivacy } from './screens'

/**
 * The routes for a signed-in resident: the Campus Living frame at /living and the two About sites, which stay open to everyone. Every other address leads back to /living
 * (the Campus Insights addresses are not theirs, and the server refuses them in any case). The tab pages are one route pair because the server's navigation names them; Updates (the bell) and notification choices are not tabs.
 */
export function LivingApp() {
  // A roommate and the community's staff have their own addresses and no resident page (the server would refuse them).
  const domain = useSession()?.user.accessDomain
  if (domain === 'HOUSEHOLD' || domain === 'LIVING_STAFF') {
    const base = domain === 'HOUSEHOLD' ? 'living/household' : 'living/team'
    return (
      <Routes>
        <Route path="about/*" element={<About />} />
        <Route path="living/about/*" element={<LivingAbout />} />
        {PreviewProductRoutes}
        <Route path={`${base}/*`} element={<LivingPersonaApp />} />
        <Route path="*" element={<Navigate to={`/${base}`} replace />} />
      </Routes>
    )
  }
  return (
    <Routes>
      <Route path="about/*" element={<About />} />
      <Route path="living/about/*" element={<LivingAbout />} />
      {PreviewProductRoutes}
      <Route path="living" element={<LivingRoot />}>
        <Route index element={<LivingHome />} />
        <Route path="welcome" element={<LivingWelcome />} />
        <Route path="me" element={<LivingMe />} />
        <Route path="me/settings" element={<LivingSettings />} />
        <Route path="me/sections" element={<LivingSections />} />
        <Route path="me/words" element={<LivingWords />} />
        <Route path="me/records" element={<LivingRecords />} />
        <Route path="me/privacy" element={<LivingPrivacy />} />
        <Route path="me/family" element={<LivingFamilyAccess />} />
        <Route path="me/notifications" element={<LivingNotifications />} />
        <Route path="updates" element={<LivingUpdates />} />
        <Route path="updates/:touchpointId" element={<LivingTouchpoint />} />
        <Route path=":phase/:tab" element={<LivingTabPage />} />
        <Route path=":phase/:tab/:page" element={<LivingTabPage />} />
        <Route path="*" element={<NotFound />} />
      </Route>
      <Route path="*" element={<ProductRedirect product="living" />} />
    </Routes>
  )
}
