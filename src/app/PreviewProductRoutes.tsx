import { Route } from 'react-router'
import { PREVIEW_PRODUCT_IDS } from '../domain/constituentApps/preview/personas'
import { EXTENSION_IDS } from '../shared/product/product'
import { ConstituentAboutSite, ConstituentApp, PictureGallery, SuiteAbout } from './screens'

/**
 * The four preview products (Family, Crew, Leasing, Connect) and the five proposed ones (Capital, Projects, Talent, Marketplace, Safety), mounted beside the About sites in every router branch (signed out, Insights, Living) because until CE4
 * they have no accounts and are open to everyone. Each address and everything under it is that product's placeholder app (CE2).
 */
export const PreviewProductRoutes = (
  <>
    <Route path="one/*" element={<SuiteAbout />} />
    {/* Development only: the picture gallery, open without signing in so it can be judged with no database. */}
    {PictureGallery && <Route path="dev/pictures" element={<PictureGallery />} />}
    {PictureGallery && <Route path="living/dev/pictures" element={<PictureGallery />} />}
    <Route path="family/about/*" element={<ConstituentAboutSite />} />
    <Route path="crew/about/*" element={<ConstituentAboutSite />} />
    <Route path="leasing/about/*" element={<ConstituentAboutSite />} />
    <Route path="connect/about/*" element={<ConstituentAboutSite />} />
    {EXTENSION_IDS.map((id) => <Route key={`${id}-about`} path={`${id}/about/*`} element={<ConstituentAboutSite />} />)}
    {EXTENSION_IDS.map((id) => <Route key={id} path={`${id}/*`} element={<ConstituentApp />} />)}
    {PREVIEW_PRODUCT_IDS.map((id) => <Route key={`${id}-preview`} path={`${id}/preview/*`} element={<ConstituentApp />} />)}
    <Route path="family/*" element={<ConstituentApp />} />
    <Route path="crew/*" element={<ConstituentApp />} />
    <Route path="leasing/*" element={<ConstituentApp />} />
    <Route path="connect/*" element={<ConstituentApp />} />
  </>
)
