import { Route, Routes } from 'react-router'
import { NotFound } from '../../../../shared/ui/NotFound'
import type { SitePage } from '../../domain/content'
import { SiteLayout } from '../../ui/SiteLayout'
import { SUITE_ICONS } from './suiteIcons'
import { SUITE_PAGES, SUITE_SITE, suitePageFor } from '../domain/content'
import { Architecture } from '../../ui/ArchitecturePages'
import { SuiteIntelligence } from './SuiteIntelligence'
import { SuiteCollaboration } from './SuiteCollaboration'
import { VisionPage } from './VisionPages'
import { SuiteJourneys } from './SuiteJourneys'
import { SuiteWork } from './SuiteWork'
import { Entrata } from '../../ui/EntrataPages'
import { Security, Status, Trust } from '../../ui/Pages'
import { SuiteApps, SuiteNext, SuiteOverview, SuitePlatform } from './SuitePages'

const PAGES: Readonly<Record<string, (p: { page: SitePage }) => React.JSX.Element>> = { '': SuiteOverview, work: SuiteWork, together: SuiteJourneys, apps: SuiteApps, platform: SuitePlatform, next: SuiteNext, architecture: Architecture, intelligence: SuiteIntelligence, collaboration: SuiteCollaboration, entrata: Entrata, trust: Trust, security: Security, status: Status, 'north-star': VisionPage }

/** The Campus One About site, mounted at /one/* outside every app frame so it works signed in or out. It holds no data from the API. */
export default function SuiteAboutSite() {
  return (
    <Routes>
      {SUITE_PAGES.map((page) => {
        const View = PAGES[page.path]
        return View ? <Route key={page.path} path={page.path} index={page.path === ''} element={<SiteLayout page={page} site={SUITE_SITE} icons={SUITE_ICONS}><View page={page} /></SiteLayout>} /> : null
      })}
      <Route path="*" element={<SiteLayout page={suitePageFor('') ?? SUITE_PAGES[0]!} site={SUITE_SITE} icons={SUITE_ICONS}><NotFound /></SiteLayout>} />
    </Routes>
  )
}
