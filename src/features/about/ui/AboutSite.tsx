import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import { NotFound } from '../../../shared/ui/NotFound'
import { SITE_PAGES, pageFor, type SitePage } from '../domain/content'
import { TOPICS } from '../domain/expansion'
import { SiteLayout } from './SiteLayout'
import { sitePagesOf } from './sitePagesOf'

const pages = sitePagesOf(() => import('./Pages'))
const Assistant = pages('Assistant')
const Demo = pages('Demo')
const Overview = pages('Overview')
const Roles = pages('Roles')
const Security = pages('Security')
const Status = pages('Status')
const Trust = pages('Trust')
const enginePages = sitePagesOf(() => import('./EnginePages'))
const Mycroft = enginePages('Mycroft')
const architecturePages = sitePagesOf(() => import('./ArchitecturePages'))
const Architecture = architecturePages('Architecture')
const intelligencePages = sitePagesOf(() => import('./IntelligencePages'))
const Intelligence = intelligencePages('Intelligence')
const dataScopeViews = sitePagesOf(() => import('./DataScopeViews'))
const AppDataScopePage = dataScopeViews('AppDataScopePage')
const collaborationViews = sitePagesOf(() => import('./CollaborationViews'))
const AppCollaborationPage = collaborationViews('AppCollaborationPage')
const entrataPages = sitePagesOf(() => import('./EntrataPages'))
const Entrata = entrataPages('Entrata')
const featurePages = sitePagesOf(() => import('./FeaturePages'))
const Product = featurePages('Product')
const Teamwork = featurePages('Teamwork')
const workbenchViews = sitePagesOf(() => import('./WorkbenchViews'))
const WorkbenchPage = workbenchViews('WorkbenchPage')
const ToolsMoved = workbenchViews('ToolsMoved')
const valuePages = sitePagesOf(() => import('./ValuePages'))
const Story = valuePages('Story')
const Value = valuePages('Value')
const expansionPages = sitePagesOf(() => import('./ExpansionPages'))
const TopicPage = expansionPages('TopicPage')
const Walkthroughs = expansionPages('Walkthroughs')
const nextPages = sitePagesOf(() => import('./NextPages'))
const ConceptPage = nextPages('ConceptPage')
const NextHub = nextPages('NextHub')
const suiteRolePage = sitePagesOf(() => import('../suite/ui/SuiteRolePage'))
const SuiteRolePage = suiteRolePage('SuiteRolePage')
const visionPages = sitePagesOf(() => import('../suite/ui/VisionPages'))
const VisionAppPage = visionPages('VisionAppPage')

/** Its own chunk: only this page needs the chart code. */
const ChartGallery = lazy(() => import('./ChartGallery'))
const Charts = ({ page }: { page: SitePage }) => <Suspense fallback={<p className="mk-wrap mk-band" role="status">Loading charts</p>}><ChartGallery page={page} /></Suspense>

const PAGES: Readonly<Record<string, (p: { page: SitePage }) => React.JSX.Element>> = {
  ...Object.fromEntries(TOPICS.map((t) => [t.path, TopicPage])), walkthroughs: Walkthroughs, '': Overview, 'campus-one': ({ page }) => <SuiteRolePage id="insights" page={page} />, story: Story, product: Product, value: Value, workbench: WorkbenchPage, mycroft: Mycroft, charts: Charts, together: Teamwork, next: NextHub, roles: Roles, architecture: Architecture, intelligence: Intelligence, datascope: ({ page }) => <AppDataScopePage id="insights" page={page} />, collaboration: ({ page }) => <AppCollaborationPage id="insights" page={page} />, entrata: Entrata, trust: Trust, assistant: Assistant, security: Security, status: Status, demo: Demo, 'north-star': ({ page }) => <VisionAppPage id="insights" page={page} />,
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
      {/* Tools moved into the Workbench page. */}
      <Route path="tools" element={<ToolsMoved to="/about/workbench" />} />
      {/* Operations was merged into Product; old links still land. */}
      <Route path="operations" element={<Navigate to="/about/product" replace />} />
      {/* Ecosystem moved to Campus One. */}
      <Route path="ecosystem" element={<Navigate to="/one/ecosystem" replace />} />
      <Route path="*" element={<SiteLayout page={pageFor('') ?? SITE_PAGES[0]!}><NotFound /></SiteLayout>} />
    </Routes>
  )
}
