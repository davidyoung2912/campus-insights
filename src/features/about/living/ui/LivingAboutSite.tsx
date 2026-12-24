import { Route, Routes } from 'react-router'
import { NotFound } from '../../../../shared/ui/NotFound'
import { Accessibility, Send, LayoutGrid, Lightbulb, BadgeCheck, BookOpen, CalendarDays, Layers, Compass, Gauge, House, Info, MessageSquare, ShieldCheck, Users, Wrench, Sparkles, Star, Handshake, Telescope, PencilRuler, type LucideIcon } from '../../../../shared/ui/icons'
import { SiteLayout } from '../../ui/SiteLayout'
import { LIVING_SITE, LIVING_SITE_PAGES, livingPageFor } from '../domain/content'
import { sitePagesOf } from '../../ui/sitePagesOf'

const agentViews = sitePagesOf(() => import('../../ui/AgentViews'))
const AppIntelligencePage = agentViews('AppIntelligencePage')
const dataScopeViews = sitePagesOf(() => import('../../ui/DataScopeViews'))
const AppDataScopePage = dataScopeViews('AppDataScopePage')
const collaborationViews = sitePagesOf(() => import('../../ui/CollaborationViews'))
const AppCollaborationPage = collaborationViews('AppCollaborationPage')
const workbenchViews = sitePagesOf(() => import('../../ui/WorkbenchViews'))
const WorkbenchPage = workbenchViews('WorkbenchPage')
const ToolsMoved = workbenchViews('ToolsMoved')
const suiteRolePage = sitePagesOf(() => import('../../suite/ui/SuiteRolePage'))
const SuiteRolePage = suiteRolePage('SuiteRolePage')
const visionPages = sitePagesOf(() => import('../../suite/ui/VisionPages'))
const VisionAppPage = visionPages('VisionAppPage')
const livingPages = sitePagesOf(() => import('./LivingPages'))
const Access = livingPages('Access')
const Architecture = livingPages('Architecture')
const Ask = livingPages('Ask')
const Trust = livingPages('Trust')
const Community = livingPages('Community')
const Fix = livingPages('Fix')
const Guarantors = livingPages('Guarantors')
const Journey = livingPages('Journey')
const Loop = livingPages('Loop')
const Next = livingPages('Next')
const Overview = livingPages('Overview')
const Privacy = livingPages('Privacy')
const Renew = livingPages('Renew')
const Status = livingPages('Status')
const Try = livingPages('Try')

import type { SitePage } from '../../domain/content'

const ICONS: Readonly<Record<string, LucideIcon>> = {
  '': House, 'north-star': Star, intelligence: Sparkles, datascope: Telescope, collaboration: Handshake, workbench: PencilRuler, 'campus-one': LayoutGrid, journey: CalendarDays, ask: Send, access: Accessibility, fix: Wrench, loop: MessageSquare, community: Users, renew: BookOpen, guarantors: Info, try: Compass, next: Lightbulb, privacy: ShieldCheck, status: Gauge, architecture: Layers, trust: BadgeCheck,
}

const PAGES: Readonly<Record<string, (p: { page: SitePage }) => React.JSX.Element>> = {
  '': Overview, intelligence: ({ page }) => <AppIntelligencePage id="living" page={page} />, datascope: ({ page }) => <AppDataScopePage id="living" page={page} />, collaboration: ({ page }) => <AppCollaborationPage id="living" page={page} />, workbench: ({ page }) => <WorkbenchPage id="living" page={page} />, 'campus-one': ({ page }) => <SuiteRolePage id="living" page={page} />, journey: Journey, ask: Ask, access: Access, fix: Fix, loop: Loop, community: Community, renew: Renew, guarantors: Guarantors, next: Next, try: Try, privacy: Privacy, status: Status, 'north-star': ({ page }) => <VisionAppPage id="living" page={page} />, architecture: Architecture, trust: Trust,
}

/** The Campus Living About site, mounted at /living/about/* outside the Living frame so it works signed in or out. It holds no data from the API. */
export default function LivingAboutSite() {
  return (
    <Routes>
      {LIVING_SITE_PAGES.map((page) => {
        const View = PAGES[page.path]
        return View ? <Route key={page.path} path={page.path} index={page.path === ''} element={<SiteLayout page={page} site={LIVING_SITE} icons={ICONS}><View page={page} /></SiteLayout>} /> : null
      })}
      {/* Tools moved into the Workbench page. */}
      <Route path="tools" element={<ToolsMoved to="/living/about/workbench" />} />
      <Route path="*" element={<SiteLayout page={livingPageFor('') ?? LIVING_SITE_PAGES[0]!} site={LIVING_SITE} icons={ICONS}><NotFound /></SiteLayout>} />
    </Routes>
  )
}
