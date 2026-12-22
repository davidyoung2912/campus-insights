import { useLocation } from 'react-router'
import { LinkButton } from '../../../shared/ui/Button'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import { House, ListChecks } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import type { LivingPageData, LivingTabData } from '../../../shared/api/types'
import { findPage } from '../domain/livingNav'
import { PAGE_BLURBS, PLANNED_NOTE, PREVIEW_NOTE, PREVIEWS, previewFacts } from '../domain/livingCopy'
import { useLiving } from '../hooks/livingContext'
import { livingTabIcon } from '../shell/livingIcons'
import LivingArrival from './LivingArrival'
import LivingBalance from './LivingBalance'
import LivingBuilding from './LivingBuilding'
import LivingFix from './LivingFix'
import LivingEvents from './LivingEvents'
import LivingHousehold from './LivingHousehold'
import LivingNeighbours from './LivingNeighbours'
import LivingShared from './LivingShared'
import LivingInspection from './LivingInspection'
import LivingMoveOut from './LivingMoveOut'
import LivingReadiness from './LivingReadiness'
import LivingRenewal from './LivingRenewal'
import LivingSettleIn from './LivingSettleIn'
import { SubNav } from './LivePage'

function Preview({ tab, page }: { tab: LivingTabData; page: LivingPageData }) {
  const { me } = useLiving()
  const spec = PREVIEWS[page.key]
  if (!me || !spec) return null
  const landing = page.route === tab.route
  const facts = previewFacts(spec.facts, me.profile)
  return (
    <>
      <PageHeader title={landing ? tab.label : page.label} subtext={spec.subtext} icon={livingTabIcon(tab.key)} back={!landing} />
      <div className="page">
        <SubNav tab={tab} current={page.route} />
        <Banner kind="info" title="Preview"><p>{PREVIEW_NOTE}</p></Banner>
        <Card labelledBy="lv-preview-h">
          <div className="living-hello">
            <Companion pose={spec.pose} size={96} />
            <div>
              <h2 id="lv-preview-h">{page.label}</h2>
              <p>{spec.intro}</p>
            </div>
          </div>
          <h3>What it will do</h3>
          <ul>{spec.willDo.map((w) => <li key={w}>{w}</li>)}</ul>
        </Card>
        {facts.length > 0 && (
          <Card labelledBy="lv-facts-h">
            <h2 id="lv-facts-h">From your lease</h2>
            <dl className="living-facts">{facts.map((f) => <div key={f.label}><dt>{f.label}</dt><dd>{f.value}</dd></div>)}</dl>
          </Card>
        )}
      </div>
    </>
  )
}

function Planned({ tab, page }: { tab: LivingTabData; page: LivingPageData }) {
  const landing = page.route === tab.route
  return (
    <>
      <PageHeader title={landing ? tab.label : page.label} subtext="Not built yet" icon={livingTabIcon(tab.key)} back={!landing} />
      <div className="page">
        <SubNav tab={tab} current={page.route} />
        <Banner kind="info" title="Planned"><p>{PLANNED_NOTE}</p></Banner>
        <Card labelledBy="lv-planned-h">
          <div className="living-hello">
            <Companion pose="thinking" size={96} />
            <div>
              <h2 id="lv-planned-h">{page.label}</h2>
              <p>{PAGE_BLURBS[page.key] ?? 'This page will arrive in a later release.'}</p>
            </div>
          </div>
        </Card>
      </div>
    </>
  )
}

/** The working pages, by page key. A key here must be in `LivingStageCatalog.LivePages`; `src/gates/livingMoveIn.test.ts` checks both ways. */
const LIVE_PAGES: Readonly<Record<string, (p: { tab: LivingTabData; page: LivingPageData }) => React.ReactElement>> = {
  readiness: (p) => <LivingReadiness {...p} />,
  documents: (p) => <LivingReadiness {...p} />,
  insurance: (p) => <LivingReadiness {...p} />,
  'move-in-slot': (p) => <LivingArrival {...p} />,
  'fast-pass': (p) => <LivingArrival {...p} />,
  parking: (p) => <LivingArrival {...p} />,
  countdown: (p) => <LivingArrival {...p} />,
  inspection: (p) => <LivingInspection {...p} />,
  'first-48-hours': (p) => <LivingSettleIn {...p} />,
  pulse: (p) => <LivingSettleIn {...p} />,
  keys: (p) => <LivingSettleIn {...p} />,
  contacts: (p) => <LivingSettleIn {...p} />,
  balance: (p) => <LivingBalance {...p} />,
  report: (p) => <LivingFix {...p} />,
  track: (p) => <LivingFix {...p} />,
  rate: (p) => <LivingFix {...p} />,
  packages: (p) => <LivingBuilding {...p} />,
  guests: (p) => <LivingBuilding {...p} />,
  amenities: (p) => <LivingBuilding {...p} />,
  introductions: (p) => <LivingHousehold {...p} />,
  agreement: (p) => <LivingHousehold {...p} />,
  chores: (p) => <LivingHousehold {...p} />,
  events: (p) => <LivingEvents {...p} />,
  announcements: (p) => <LivingNeighbours {...p} />,
  board: (p) => <LivingNeighbours {...p} />,
  clubs: (p) => <LivingNeighbours {...p} />,
  packing: (p) => <LivingShared {...p} />,
  bills: (p) => <LivingShared {...p} />,
  'your-offer': (p) => <LivingRenewal {...p} />,
  sync: (p) => <LivingRenewal {...p} />,
  options: (p) => <LivingRenewal {...p} />,
  'self-audit': (p) => <LivingMoveOut {...p} />,
  tracker: (p) => <LivingMoveOut {...p} />,
  forwarding: (p) => <LivingMoveOut {...p} />,
  donations: (p) => <LivingMoveOut {...p} />,
  'final-bills': (p) => <LivingMoveOut {...p} />,
  farewell: (p) => <LivingMoveOut {...p} />,
}

/** A page under one of the current phase's tabs: a working page, a read-only preview, or a plain "not built yet" page. An address outside the phase says so and points the way. */
export default function LivingTabPage() {
  const { me } = useLiving()
  const { pathname } = useLocation()
  if (!me) return null
  const hit = findPage(pathname, me.tabs)
  if (!hit) {
    return (
      <>
        <PageHeader title="Not in your phase" subtext="This page is not part of your current lease phase" icon={House} back />
        <div className="page">
          <Card>
            <p>You will not find this page in the {me.stage.label} phase. Every page you can open is listed under All sections.</p>
            <div className="button-stack">
              <LinkButton icon={ListChecks} to="/living/me/sections">All sections</LinkButton>
              <LinkButton icon={House} to="/living" variant="secondary">Home</LinkButton>
            </div>
          </Card>
        </div>
      </>
    )
  }
  const live = hit.page.availability === 'LIVE' ? LIVE_PAGES[hit.page.key] : undefined
  if (live) return live({ tab: hit.tab, page: hit.page })
  return hit.page.availability === 'PREVIEW' && PREVIEWS[hit.page.key] ? <Preview tab={hit.tab} page={hit.page} /> : <Planned tab={hit.tab} page={hit.page} />
}
