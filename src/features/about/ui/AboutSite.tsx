import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import { NotFound } from '../../../shared/ui/NotFound'
import { SITE_PAGES, pageFor, type SitePage } from '../domain/content'
import { Assistant, Demo, Overview, Roles, Security, Status, Trust } from './Pages'
import { Mycroft } from './EnginePages'
import { Architecture } from './ArchitecturePages'
import { Intelligence } from './IntelligencePages'
import { AppCollaborationPage } from './CollaborationViews'
import { Entrata } from './EntrataPages'
import { Ecosystem } from './EcosystemPages'
import { Product, Teamwork, Tools } from './FeaturePages'
import { Story, Value } from './ValuePages'
import { TopicPage, Walkthroughs } from './ExpansionPages'
import { TOPICS } from '../domain/expansion'
import { SiteLayout } from './SiteLayout'
import { ConceptPage, NextHub } from './NextPages'
import { SuiteRolePage } from '../suite/ui/SuiteRolePage'
import { VisionAppPage } from '../suite/ui/VisionPages'

/** Its own chunk: only this page needs the chart code. */
const ChartGallery = lazy(() => import('./ChartGallery'))
const Charts = ({ page }: { page: SitePage }) => <Suspense fallback={<p className="mk-wrap mk-band" role="status">Loading charts</p>}><ChartGallery page={page} /></Suspense>

const PAGES: Readonly<Record<string, (p: { page: SitePage }) => React.JSX.Element>> = {
  ...Object.fromEntries(TOPICS.map((t) => [t.path, TopicPage])), walkthroughs: Walkthroughs, '': Overview, 'campus-one': ({ page }) => <SuiteRolePage id="insights" page={page} />, story: Story, product: Product, value: Value, tools: Tools, mycroft: Mycroft, charts: Charts, together: Teamwork, next: NextHub, ecosystem: Ecosystem, roles: Roles, architecture: Architecture, intelligence: Intelligence, collaboration: ({ page }) => <AppCollaborationPage id="insights" page={page} />, entrata: Entrata, trust: Trust, assistant: Assistant, security: Security, status: Status, demo: Demo, 'north-star': ({ page }) => <VisionAppPage id="insights" page={page} />,
}

/**
 * About: the marketing site for the product, mounted at /about/* outside the app frame so it works signed in or out. It holds no data from the API.
 * The pages and their words live in `domain/content.ts`.
 */
export default function AboutSite() {
  return (
    <Routes>
      {SITE_PAGES.map((page) => {
        const View = PAGES[page.path]
        return View ? <Route key={page.path} path={page.path} index={page.path === ''} element={<SiteLayout page={page}><View page={page} /></SiteLayout>} /> : null
      })}
      <Route path="next/:slug" element={<SiteLayout page={pageFor('next') ?? SITE_PAGES[0]!} hideNext><ConceptPage /></SiteLayout>} />
      {/* Operations was merged into Product; old links still land. */}
      <Route path="operations" element={<Navigate to="/about/product" replace />} />
      <Route path="*" element={<SiteLayout page={pageFor('') ?? SITE_PAGES[0]!}><NotFound /></SiteLayout>} />
    </Routes>
  )
}
