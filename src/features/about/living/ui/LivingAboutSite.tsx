import { Route, Routes } from 'react-router'
import { NotFound } from '../../../../shared/ui/NotFound'
import { BookOpen, CalendarDays, Compass, Gauge, House, Info, MessageSquare, ShieldCheck, Users, Wrench, type LucideIcon } from '../../../../shared/ui/icons'
import type { SitePage } from '../../domain/content'
import { SiteLayout } from '../../ui/SiteLayout'
import { LIVING_SITE, LIVING_SITE_PAGES, livingPageFor } from '../domain/content'
import { Community, Fix, Guarantors, Journey, Loop, Overview, Privacy, Renew, Status, Try } from './LivingPages'

const ICONS: Readonly<Record<string, LucideIcon>> = {
  '': House, journey: CalendarDays, fix: Wrench, loop: MessageSquare, community: Users, renew: BookOpen, guarantors: Info, try: Compass, privacy: ShieldCheck, status: Gauge,
}

const PAGES: Readonly<Record<string, (p: { page: SitePage }) => React.JSX.Element>> = {
  '': Overview, journey: Journey, fix: Fix, loop: Loop, community: Community, renew: Renew, guarantors: Guarantors, try: Try, privacy: Privacy, status: Status,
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
