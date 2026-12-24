import { Route, Routes } from 'react-router'
import { NotFound } from '../../../../shared/ui/NotFound'
import { SiteLayout } from '../../ui/SiteLayout'
import { SUITE_ICONS } from './suiteIcons'
import { SUITE_PAGES, SUITE_SITE, suitePageFor } from '../domain/content'
import { sitePagesOf } from '../../ui/sitePagesOf'

const architecturePages = sitePagesOf(() => import('../../ui/ArchitecturePages'))
const Architecture = architecturePages('Architecture')
const suiteIntelligence = sitePagesOf(() => import('./SuiteIntelligence'))
const SuiteIntelligence = suiteIntelligence('SuiteIntelligence')
const suiteDataScope = sitePagesOf(() => import('./SuiteDataScope'))
const SuiteDataScope = suiteDataScope('SuiteDataScope')
const suiteCollaboration = sitePagesOf(() => import('./SuiteCollaboration'))
const SuiteCollaboration = suiteCollaboration('SuiteCollaboration')
const workbenchViews = sitePagesOf(() => import('../../ui/WorkbenchViews'))
const WorkbenchPage = workbenchViews('WorkbenchPage')
const ToolsMoved = workbenchViews('ToolsMoved')
const visionPages = sitePagesOf(() => import('./VisionPages'))
const VisionPage = visionPages('VisionPage')
const suiteJourneys = sitePagesOf(() => import('./SuiteJourneys'))
const SuiteJourneys = suiteJourneys('SuiteJourneys')
const suiteWork = sitePagesOf(() => import('./SuiteWork'))
const SuiteWork = suiteWork('SuiteWork')
const ecosystemPages = sitePagesOf(() => import('../../ui/EcosystemPages'))
const Ecosystem = ecosystemPages('Ecosystem')
const entrataPages = sitePagesOf(() => import('../../ui/EntrataPages'))
const Entrata = entrataPages('Entrata')
const pages = sitePagesOf(() => import('../../ui/Pages'))
const Security = pages('Security')
const Status = pages('Status')
const Trust = pages('Trust')
const suitePages = sitePagesOf(() => import('./SuitePages'))
const SuiteApps = suitePages('SuiteApps')
const SuiteNext = suitePages('SuiteNext')
const SuiteOverview = suitePages('SuiteOverview')
const SuitePlatform = suitePages('SuitePlatform')

import type { SitePage } from '../../domain/content'

const PAGES: Readonly<Record<string, (p: { page: SitePage }) => React.JSX.Element>> = { '': SuiteOverview, work: SuiteWork, together: SuiteJourneys, apps: SuiteApps, platform: SuitePlatform, ecosystem: Ecosystem, next: SuiteNext, architecture: Architecture, intelligence: SuiteIntelligence, datascope: SuiteDataScope, collaboration: SuiteCollaboration, workbench: ({ page }) => <WorkbenchPage page={page} suite />, entrata: Entrata, trust: Trust, security: Security, status: Status, 'north-star': VisionPage }

/** The Campus One About site, mounted at /one/* outside every app frame so it works signed in or out. It holds no data from the API. */
export default function SuiteAboutSite() {
  return (
    <Routes>
      {SUITE_PAGES.map((page) => {
        const View = PAGES[page.path]
        return View ? <Route key={page.path} path={page.path} index={page.path === ''} element={<SiteLayout page={page} site={SUITE_SITE} icons={SUITE_ICONS}><View page={page} /></SiteLayout>} /> : null
      })}
      {/* Tools moved into the Workbench page. */}
      <Route path="tools" element={<ToolsMoved to="/one/workbench" />} />
      <Route path="*" element={<SiteLayout page={suitePageFor('') ?? SUITE_PAGES[0]!} site={SUITE_SITE} icons={SUITE_ICONS}><NotFound /></SiteLayout>} />
    </Routes>
  )
}
