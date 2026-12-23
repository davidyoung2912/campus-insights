import { Route, Routes } from 'react-router'
import { NotFound } from '../../../../shared/ui/NotFound'
import { Accessibility, Send, LayoutGrid, Lightbulb, BadgeCheck, BookOpen, CalendarDays, Layers, Compass, Gauge, House, Info, MessageSquare, ShieldCheck, Users, Wrench, Sparkles, Star, Handshake, type LucideIcon } from '../../../../shared/ui/icons'
import type { SitePage } from '../../domain/content'
import { SiteLayout } from '../../ui/SiteLayout'
import { AppIntelligencePage } from '../../ui/AgentViews'
import { AppCollaborationPage } from '../../ui/CollaborationViews'
import { SuiteRolePage } from '../../suite/ui/SuiteRolePage'
import { VisionAppPage } from '../../suite/ui/VisionPages'
import { LIVING_SITE, LIVING_SITE_PAGES, livingPageFor } from '../domain/content'
import { Access, Architecture, Ask, Trust, Community, Fix, Guarantors, Journey, Loop, Next, Overview, Privacy, Renew, Status, Try } from './LivingPages'

const ICONS: Readonly<Record<string, LucideIcon>> = {
  '': House, 'north-star': Star, intelligence: Sparkles, collaboration: Handshake, 'campus-one': LayoutGrid, journey: CalendarDays, ask: Send, access: Accessibility, fix: Wrench, loop: MessageSquare, community: Users, renew: BookOpen, guarantors: Info, try: Compass, next: Lightbulb, privacy: ShieldCheck, status: Gauge, architecture: Layers, trust: BadgeCheck,
}

const PAGES: Readonly<Record<string, (p: { page: SitePage }) => React.JSX.Element>> = {
  '': Overview, intelligence: ({ page }) => <AppIntelligencePage id="living" page={page} />, collaboration: ({ page }) => <AppCollaborationPage id="living" page={page} />, 'campus-one': ({ page }) => <SuiteRolePage id="living" page={page} />, journey: Journey, ask: Ask, access: Access, fix: Fix, loop: Loop, community: Community, renew: Renew, guarantors: Guarantors, next: Next, try: Try, privacy: Privacy, status: Status, 'north-star': ({ page }) => <VisionAppPage id="living" page={page} />, architecture: Architecture, trust: Trust,
}

/** The Campus Living About site, mounted at /living/about/* outside the Living frame so it works signed in or out. It holds no data from the API. */
export default function LivingAboutSite() {
  return (
    <Routes>
      {LIVING_SITE_PAGES.map((page) => {
        const View = PAGES[page.path]
        return View ? <Route key={page.path} path={page.path} index={page.path === ''} element={<SiteLayout page={page} site={LIVING_SITE} icons={ICONS}><View page={page} /></SiteLayout>} /> : null
      })}
      <Route path="*" element={<SiteLayout page={livingPageFor('') ?? LIVING_SITE_PAGES[0]!} site={LIVING_SITE} icons={ICONS}><NotFound /></SiteLayout>} />
    </Routes>
  )
}
