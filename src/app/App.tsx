import { lazy, Suspense, useEffect, useState } from 'react'
import { QueryClientProvider } from '@tanstack/react-query'
import { BrowserRouter, Route, Routes } from 'react-router'
import { ProductRedirect } from './ProductRedirect'
import { SignedOutPage } from './SignedOutPage'
import { isSuitePath, productForDomain, productForPath } from '../shared/product/product'
import { ProductHead } from '../shared/product/ProductHead'
import { KeepStateRedirect } from './KeepStateRedirect'
import type { DataScopeSaved } from '../shared/api/types'
import { authProvider } from '../shared/auth/instance'
import { useSession } from '../shared/auth/useSession'
import { holdRemaining } from '../shared/design/loading'
import { createQueryClient } from '../shared/api/queryClient'
import { WorkspaceProvider } from '../shared/workspace/WorkspaceProvider'
import { NotFound } from '../shared/ui/NotFound'
import { Splash } from '../shared/ui/Splash'
import { ScrollHints } from '../shared/ui/ScrollHints'
import { ToolsDrawerContext } from '../shared/tools/toolsSlot'
import { EverydayToolsDrawer } from './EverydayTools'
import { SharedOutside, Handovers, Answers, RollOuts, Season, Predictions, Automations, DecisionRequests, DecisionRequest, About, LivingAbout, PersonaIntro, Analysis, DataHealth, Mycroft, MycroftEvents, MycroftFindings, Finding, MycroftActivity, MycroftSimulator, MycroftConfig, MycroftDelivery, MycroftRule, MycroftFindingAdmin, WinstonAdmin, Governance, Reference, Access, PropertyStructure, SearchPage, Meetings, Assistant, Asset, Development, Facilities, CrewReview, Investor, Legal, Partnerships, Finance, FinanceProperty, Marketing, Procurement, Home, Me, MeSettings, Performance, Property, NoiTreePage, RecordPage, Planners, ProcessTimePage, ValueRecordPage, Reports, WidgetGallery, Work, Notices, Responsibilities, Pricing, Collections, Turns, Maintenance, Approvals, Snapshots, WorkAction, WorkException, WorkCase, Places, Place, PlaceThreadPage, Announcements, Incidents, ResidentNoticesScreen, DayPage, FieldPage, Ahead, Cycles, Cycle, Commentary, Kpi, Alerts, ResidentComms, Reviews, Review, Team, Decisions, PageCollections, Following, Weekly, ExportCentre, ReportBuilder, Packs, Compare, Slack, SlackHealth, SlackShared, DataScope, DataScopeSavedLink, LeasingExplore, LivingExplore, CrewExplore, ConnectExplore } from './screens'
import { TeamExploreContext } from '../shared/datascope/teamExplore'
import { ScheduleAnalysisContext } from '../shared/datascope/scheduleAnalysis'
import { HomeAfterSignIn } from './HomeAfterSignIn'
import { IntroGate } from './IntroGate'
import { Shell } from './shell/Shell'
import { LivingApp } from './LivingApp'
import { PreviewProductRoutes } from './PreviewProductRoutes'

const queryClient = createQueryClient()

/** Whatever ends a session (sign-out, an expired refresh, another tab) also empties the cache, so the next person never sees the last one's data. */
authProvider.subscribe(() => { if (!authProvider.current()) queryClient.clear() })

/**
 * The root. The session is restored through the refresh cookie before anything is drawn, then the sign-in page or the app shows. Route guards
 * are for convenience only: every API call is authorised by the server.
 */
const TEAM_EXPLORE = { leasing: <LeasingExplore />, living: <LivingExplore />, crew: <CrewExplore />, connect: <ConnectExplore /> }

const LazyScheduleDialog = lazy(() => import('../features/reports/ui/ScheduleDialog'))
const scheduleAnalysis = (saved: DataScopeSaved, onClose: () => void) => <Suspense fallback={null}><LazyScheduleDialog saved={saved} onClose={onClose} /></Suspense>

export default function App() {
  const [restored, setRestored] = useState(false)
  // The splash stays up for at least the minimum, counted from when the page began loading, so a fast restore is not a flash.
  useEffect(() => { void authProvider.restore().finally(() => { window.setTimeout(() => setRestored(true), holdRemaining(0, performance.now())) }) }, [])
  const session = useSession()
  const own = session ? productForDomain(session.user.accessDomain) : null
  if (!restored) return <Splash label="Restoring your session" product={productForPath(window.location.pathname)} suite={isSuitePath(window.location.pathname) || window.location.pathname === '/'} />
  return (
    <QueryClientProvider client={queryClient}>
    <ToolsDrawerContext value={EverydayToolsDrawer}>
      <TeamExploreContext value={TEAM_EXPLORE}>
      <ScheduleAnalysisContext value={scheduleAnalysis}>
      <BrowserRouter>
        <ProductHead />
        <HomeAfterSignIn signedIn={!!session} />
        {own === 'family' || own === 'crew' || own === 'leasing' || own === 'connect' ? (
          // A person of one of the four Campus apps has that app only: no Insights workspace is loaded (the server would refuse it), and every other address leads to their app.
          <Routes>
            <Route path="about/*" element={<About />} />
            <Route path="living/about/*" element={<LivingAbout />} />
            {PreviewProductRoutes}
            <Route path="*" element={<ProductRedirect product={own} />} />
          </Routes>
        ) : own === 'living' ? (
          // A resident has their own routes and record; no Campus Insights workspace is loaded for them (the server would refuse it).
          <LivingApp />
        ) : session ? (
        <WorkspaceProvider key={session.user.userId} userId={session.user.userId}>
            <Routes>
              {/* The About site is a marketing site with its own frame, so it sits beside the app frame, not inside it. */}
              <Route path="about/*" element={<About />} />
              <Route path="living/about/*" element={<LivingAbout />} />
              {PreviewProductRoutes}
              {/* Sign-in pages and the other product's addresses lead back into the app (ProductRedirect); the server is the control. */}
              <Route path="sign-in" element={<ProductRedirect product="insights" />} />
              <Route path="living/*" element={<ProductRedirect product="insights" />} />
              <Route element={<Shell />}>
                <Route index element={<IntroGate><Home /></IntroGate>} />
                <Route path="welcome" element={<PersonaIntro />} />
                <Route path="performance" element={<Performance />} />
                <Route path="records/:kind/:recordId" element={<RecordPage />} />
                <Route path="performance/properties/:propertyId" element={<Property />} />
                <Route path="performance/properties/:propertyId/structure" element={<PropertyStructure />} />
                <Route path="finance" element={<Finance />} />
                <Route path="finance/properties/:propertyId" element={<FinanceProperty />} />
                <Route path="finance/why" element={<NoiTreePage />} />
                <Route path="planners" element={<Planners />} />
                <Route path="season" element={<Season />} />
                <Route path="predictions" element={<Predictions />} />
                <Route path="work/automations" element={<Automations />} />
                <Route path="process" element={<ProcessTimePage />} />
                <Route path="value" element={<ValueRecordPage />} />
                <Route path="facilities" element={<Facilities />} />
                <Route path="procurement" element={<Procurement />} />
                <Route path="marketing" element={<Marketing />} />
                <Route path="asset" element={<Asset />} />
                <Route path="development" element={<Development />} />
                <Route path="partnerships" element={<Partnerships />} />
                <Route path="investor" element={<Investor />} />
                <Route path="legal" element={<Legal />} />
                <Route path="kpi/:metricCode" element={<Kpi />} />
                <Route path="pricing" element={<Pricing />} />
                <Route path="collections" element={<Collections />} />
                <Route path="turns" element={<Turns />} />
                <Route path="maintenance" element={<Maintenance />} />
                <Route path="crew-review" element={<CrewReview />} />
                <Route path="work/approvals" element={<Approvals />} />
                <Route path="resident-comms" element={<ResidentComms />} />
                <Route path="reviews" element={<Reviews />} />
                <Route path="reviews/:reviewCode" element={<Review />} />
                <Route path="work" element={<Work />} />
                <Route path="work/actions/:actionId" element={<WorkAction />} />
                <Route path="work/exceptions/:exceptionId" element={<WorkException />} />
                <Route path="work/cases/:caseId" element={<WorkCase />} />
                <Route path="work/places" element={<Places />} />
                <Route path="work/places/threads/:threadId" element={<PlaceThreadPage />} />
                <Route path="work/places/:kind/:placeKey" element={<Place />} />
                <Route path="work/incidents" element={<Incidents />} />
                <Route path="work/incidents/:incidentId" element={<Incidents />} />
                <Route path="work/notices" element={<ResidentNoticesScreen />} />
                <Route path="work/announcements" element={<Announcements />} />
                <Route path="work/announcements/:announcementId" element={<Announcements />} />
                <Route path="work/day" element={<DayPage />} />
                <Route path="work/field" element={<FieldPage />} />
                <Route path="work/ahead" element={<Ahead />} />
                <Route path="work/cycles" element={<Cycles />} />
                <Route path="work/cycles/:cycleId" element={<Cycle />} />
                <Route path="work/commentary" element={<Commentary />} />
                <Route path="work/decision-requests" element={<DecisionRequests />} />
                <Route path="work/shared-outside" element={<SharedOutside />} />
                <Route path="work/handovers" element={<Handovers />} />
                <Route path="work/answers" element={<Answers />} />
                <Route path="work/roll-outs" element={<RollOuts />} />
                <Route path="work/roll-outs/:rollOutId" element={<RollOuts />} />
                <Route path="work/decision-requests/:requestId" element={<DecisionRequest />} />
                <Route path="analysis" element={<Analysis />} />
                <Route path="datascope" element={<DataScope />} />
                <Route path="datascope/a/:analysisId" element={<DataScopeSavedLink />} />
                <Route path="me/winston" element={<Assistant />} />
                <Route path="me/assistant" element={<KeepStateRedirect to="/me/winston" />} />
                <Route path="me/data-health" element={<DataHealth />} />
                <Route path="mycroft" element={<Mycroft />} />
                <Route path="mycroft/events" element={<MycroftEvents />} />
                <Route path="mycroft/findings" element={<MycroftFindings />} />
                <Route path="findings/:findingId" element={<Finding />} />
                <Route path="mycroft/activity" element={<MycroftActivity />} />
                <Route path="mycroft/simulator" element={<MycroftSimulator />} />
                <Route path="mycroft/configuration" element={<MycroftConfig />} />
                <Route path="mycroft/delivery" element={<MycroftDelivery />} />
                <Route path="mycroft/rules/:ruleCode" element={<MycroftRule />} />
                <Route path="mycroft/findings/:findingId" element={<MycroftFindingAdmin />} />
                <Route path="winston" element={<WinstonAdmin />} />
                <Route path="search" element={<SearchPage />} />
                <Route path="alerts" element={<Alerts />} />
                <Route path="me/meetings" element={<Meetings />} />
                <Route path="me/access" element={<Access />} />
                <Route path="me/governance" element={<Governance />} />
                <Route path="me/glossary" element={<Reference />} />
                <Route path="me/responsibilities" element={<Responsibilities />} />
                <Route path="me/notices" element={<Notices />} />
                <Route path="me/slack" element={<Slack />} />
                <Route path="me/slack/channels" element={<SlackHealth />} />
                <Route path="me/slack/shared" element={<SlackShared />} />
                {WidgetGallery && <Route path="dev/widgets" element={<WidgetGallery />} />}
                <Route path="me" element={<Me />} />
                <Route path="me/settings" element={<MeSettings />} />
                <Route path="me/reports" element={<Reports />} />
                <Route path="me/snapshots" element={<Snapshots />} />
                <Route path="me/team" element={<Team />} />
                <Route path="me/decisions" element={<Decisions />} />
                <Route path="me/collections" element={<PageCollections />} />
                <Route path="me/following" element={<Following />} />
                <Route path="me/weekly" element={<Weekly />} />
                <Route path="me/exports" element={<ExportCentre />} />
                <Route path="me/report-builder" element={<ReportBuilder />} />
                <Route path="me/packs" element={<Packs />} />
                <Route path="me/compare" element={<Compare />} />
                <Route path="*" element={<NotFound />} />
              </Route>
            </Routes>
        </WorkspaceProvider>
        ) : (
          // Signed out there is no shell: the launcher, each product's sign-in and About site stand alone (see signedOutRoute).
          <Routes>
            <Route path="about/*" element={<About />} />
            <Route path="living/about/*" element={<LivingAbout />} />
            {PreviewProductRoutes}
            <Route path="*" element={<SignedOutPage />} />
          </Routes>
        )}
      </BrowserRouter>
      </ScheduleAnalysisContext>
      </TeamExploreContext>
      <ScrollHints />
    </ToolsDrawerContext>
    </QueryClientProvider>
  )
}
