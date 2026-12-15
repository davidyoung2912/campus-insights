import { Route } from 'react-router'
import { ConstituentAboutSite, ConstituentApp, SuiteAbout } from './screens'

/**
 * The four preview products (Family, Crew, Leasing, Connect), mounted beside the About sites in every router branch (signed out, Insights, Living) because until CE4
 * they have no accounts and are open to everyone. Each address and everything under it is that product's placeholder app (CE2).
 */
export const PreviewProductRoutes = (
  <>
    <Route path="one/*" element={<SuiteAbout />} />
    <Route path="family/about/*" element={<ConstituentAboutSite />} />
    <Route path="crew/about/*" element={<ConstituentAboutSite />} />
    <Route path="leasing/about/*" element={<ConstituentAboutSite />} />
    <Route path="connect/about/*" element={<ConstituentAboutSite />} />
    <Route path="family/*" element={<ConstituentApp />} />
    <Route path="crew/*" element={<ConstituentApp />} />
    <Route path="leasing/*" element={<ConstituentApp />} />
    <Route path="connect/*" element={<ConstituentApp />} />
  </>
)
