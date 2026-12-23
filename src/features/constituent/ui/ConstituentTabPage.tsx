import type { AppId } from '../../../shared/product/product'
import type { ReactElement } from 'react'
import { useParams } from 'react-router'
import { Banner } from '../../../shared/ui/Banner'
import { LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import { House, LogIn } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { tipKey } from '../../../domain/constituentApps/tipKey'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { appBase, canReachTab, findTab, homeTab, pagesFor, type TabDef } from '../domain/apps'
import { useConstituent } from '../hooks/constituentContext'
import { constituentTabIcon } from '../shell/constituentIcons'
import ConstituentHome from './ConstituentHome'
import { isLivePage } from '../domain/familyTasks'
import { LeasingPersonPage, LeasingQuestionsPage } from './LeasingAsk'
import { LeasingTourPage } from './LeasingTour'
import { LeasingApplyPage, LeasingSavedPage } from './LeasingProspect'
import { APPLICATION_SLUGS } from '../domain/leasingApplication'
import {
  ApplicationChecklistPage, ApplicationContinuityPage, ApplicationCorrectionsPage, ApplicationDocumentsPage, ApplicationIdentityPage, ApplicationMessagesPage, ApplicationTermsPage, ApplicationTimelinePage,
} from './LeasingApplication'
import { ApplicationFeesPage, ApplicationInvitationsPage, ApplicationSignaturePage, ApplicationTransitionPage } from './LeasingHandover'
import {
  PartyChecklistPage, PartyCorrectionsPage, PartyDocumentsPage, PartyIdentityPage, PartyInvitationPage, PartySignaturePage, PartyTermsPage, PartyTimelinePage,
} from './LeasingParty'
import { LeasingSharePage } from './LeasingShare'
import { DESK_SLUGS } from '../domain/leasingDesk'
import {
  DeskActivityPage, DeskApplicationPage, DeskContextPage, DeskEscalationPage, DeskInboxPage, DeskNextStepPage, DeskOwnershipPage, DeskQualityPage, DeskQueuePage, DeskSharePage, DeskTimelinePage,
  DeskToursPage,
} from './LeasingDesk'
import { MANAGER_SLUGS } from '../domain/leasingManager'
import {
  ManagerBriefPage, ManagerCapacityPage, ManagerConversionPage, ManagerCoveragePage, ManagerFalloutPage, ManagerFindingsPage, ManagerFunnelPage, ManagerOffersPage, ManagerPeersPage, ManagerPlansPage,
  ManagerResponsePage, ManagerSourcesPage,
} from './LeasingManager'
import { MARKETING_SLUGS } from '../domain/leasingMarketing'
import {
  MarketingCalendarPage, MarketingContentPage, MarketingExperimentsPage, MarketingLandingPageBuilder, MarketingListingsPage, MarketingPackPage, MarketingPreferencesPage, MarketingQualityPage,
  MarketingReferralPage, MarketingRegistryPage, MarketingReputationPage, MarketingSpendPage,
} from './LeasingMarketing'
import { TOUR_DAY_SLUGS } from '../domain/leasingTourDay'
import {
  LeasingSelfGuidedPage, TourRosterPage, TourCheckInPage, TourRoutePage, TourPointsPage, TourCredentialPage, TourEventsPage, TourReadinessPage, TourOutcomePage, TourNoShowPage, TourExceptionPage, TourMessagesPage, TourCloseoutPage,
} from './LeasingTourDay'
import { SUPPORT_SLUGS } from '../domain/leasingSupport'
import {
  SupportContactPage, SupportCostsPage, SupportFamilyPage, SupportFaqPage, SupportGuarantorPage, SupportMoveInPage, SupportNotesPage, SupportNotificationsPage, SupportPartyPage, SupportPrivacyPage,
  SupportShortlistPage, SupportTourPage,
} from './LeasingSupport'

const SUPPORT_PAGES: Readonly<Record<string, () => ReactElement>> = {
  [SUPPORT_SLUGS.tour]: SupportTourPage,
  [SUPPORT_SLUGS.shortlist]: SupportShortlistPage,
  [SUPPORT_SLUGS.costs]: SupportCostsPage,
  [SUPPORT_SLUGS.faq]: SupportFaqPage,
  [SUPPORT_SLUGS.party]: SupportPartyPage,
  [SUPPORT_SLUGS.notes]: SupportNotesPage,
  [SUPPORT_SLUGS.guarantor]: SupportGuarantorPage,
  [SUPPORT_SLUGS.moveIn]: SupportMoveInPage,
  [SUPPORT_SLUGS.privacy]: SupportPrivacyPage,
  [SUPPORT_SLUGS.contact]: SupportContactPage,
  [SUPPORT_SLUGS.notifications]: SupportNotificationsPage,
  [SUPPORT_SLUGS.family]: SupportFamilyPage,
}

const DESK_PAGES: Readonly<Record<string, () => ReactElement>> = {
  [DESK_SLUGS.inbox]: DeskInboxPage,
  [DESK_SLUGS.ownership]: DeskOwnershipPage,
  [DESK_SLUGS.context]: DeskContextPage,
  [DESK_SLUGS.queue]: DeskQueuePage,
  [DESK_SLUGS.timeline]: DeskTimelinePage,
  [DESK_SLUGS.share]: DeskSharePage,
  [DESK_SLUGS.tours]: DeskToursPage,
  [DESK_SLUGS.application]: DeskApplicationPage,
  [DESK_SLUGS.nextStep]: DeskNextStepPage,
  [DESK_SLUGS.escalation]: DeskEscalationPage,
  [DESK_SLUGS.activity]: DeskActivityPage,
  [DESK_SLUGS.quality]: DeskQualityPage,
}

const APPLICATION_PAGES: Readonly<Record<string, () => ReactElement>> = {
  [APPLICATION_SLUGS.continuity]: ApplicationContinuityPage,
  [APPLICATION_SLUGS.identity]: ApplicationIdentityPage,
  [APPLICATION_SLUGS.checklist]: ApplicationChecklistPage,
  [APPLICATION_SLUGS.documents]: ApplicationDocumentsPage,
  [APPLICATION_SLUGS.timeline]: ApplicationTimelinePage,
  [APPLICATION_SLUGS.corrections]: ApplicationCorrectionsPage,
  [APPLICATION_SLUGS.messages]: ApplicationMessagesPage,
  [APPLICATION_SLUGS.terms]: ApplicationTermsPage,
  [APPLICATION_SLUGS.invitation]: ApplicationInvitationsPage,
  [APPLICATION_SLUGS.signature]: ApplicationSignaturePage,
  [APPLICATION_SLUGS.fees]: ApplicationFeesPage,
  [APPLICATION_SLUGS.transition]: ApplicationTransitionPage,
}

/** A co-applicant's and guarantor's own version of the pages they reach (LSG11). */
const PARTY_PAGES: Readonly<Record<string, () => ReactElement>> = {
  [APPLICATION_SLUGS.identity]: PartyIdentityPage,
  [APPLICATION_SLUGS.checklist]: PartyChecklistPage,
  [APPLICATION_SLUGS.documents]: PartyDocumentsPage,
  [APPLICATION_SLUGS.timeline]: PartyTimelinePage,
  [APPLICATION_SLUGS.corrections]: PartyCorrectionsPage,
  [APPLICATION_SLUGS.invitation]: PartyInvitationPage,
  [APPLICATION_SLUGS.signature]: PartySignaturePage,
  [APPLICATION_SLUGS.terms]: PartyTermsPage,
}
const PARTY_PROFILES: ReadonlySet<string> = new Set(['co_applicant', 'guarantor'])
import { FamilyGuarantyPage, FamilyInsurancePage, FamilyTasksPage } from './FamilyDocuments'
import { FamilyChargesPage, FamilyPayPage } from './FamilyMoney'
import { CrewQueuePage } from './CrewJobs'
import { CrewFlowPicture } from './CrewFlowPicture'
import { ConnectFlowPicture } from './ConnectFlowPicture'
import { CrewBatchesPage, CrewSchedulePage } from './CrewBatches'
import { FamilyArrivalPage, FamilyChecklistPage, FamilyNoticesPage } from './FamilyMoveIn'
import { LIVING_HOUSEHOLD_APP, LIVING_TEAM_APP } from '../domain/livingPersonas'
import { PagePlan } from './PagePlan'
import { FamilySharingPage } from './FamilySharing'
import { sharingViewOf } from '../domain/familySharing'
import { FamilySupporterPage } from './FamilySupporter'
import { FamilyDelegatePage } from './FamilyDelegate'
import { supporterViewOf } from '../domain/familySupporter'
import { delegateViewOf } from '../domain/familyDelegate'
import { guarantyViewOf } from '../domain/familyGuaranty'
import { FamilyGuarantyRecordPage } from './FamilyGuaranty'
import { FamilyPayerPage } from './FamilyPayer'
import { payerViewOf } from '../domain/familyPayer'
import { SubNav } from './SubNav'

import { HouseholdPage } from './LivingHouseholdPages'
import { DeskPage } from './LivingDeskPages'
import { AssistantPage } from './LivingAssistantPages'
import { LivingManagerPage } from './LivingManagerPages'

/** A tab a relationship does not include: says so and why, which is the point of showing it. For a visitor it offers to verify instead. */
function Locked({ tab }: { tab: TabDef }) {
  const { app, profile } = useConstituent()
  return (
    <>
      <PageHeader title={tab.label} subtext="Not part of your relationship" icon={constituentTabIcon(app.id, tab.key)} back />
      <div className="page">
        <Banner kind="warning" title="Not available to you"><p>{profile.lockedNote || 'This is not part of your relationship.'}</p></Banner>
        <Card>
          <div className="constituent-hello">
            <Companion pose="sorry" size={96} />
            <p>Which pages you see follows your relationship, and the server will enforce the same rule when real accounts arrive. Hiding a button is never the control.</p>
          </div>
          <p className="row">
            <LinkButton icon={House} to={appBase(app)} variant="secondary">Back to Home</LinkButton>
            {app.publicEntry && <LinkButton icon={LogIn} to={`/${app.id}/sign-in`}>Verify to continue</LinkButton>}
          </p>
        </Card>
      </div>
    </>
  )
}

const TOUR_DAY_PAGES: Readonly<Record<string, () => ReactElement>> = {
  [TOUR_DAY_SLUGS.roster]: TourRosterPage,
  [TOUR_DAY_SLUGS.checkIn]: TourCheckInPage,
  [TOUR_DAY_SLUGS.route]: TourRoutePage,
  [TOUR_DAY_SLUGS.points]: TourPointsPage,
  [TOUR_DAY_SLUGS.credential]: TourCredentialPage,
  [TOUR_DAY_SLUGS.events]: TourEventsPage,
  [TOUR_DAY_SLUGS.readiness]: TourReadinessPage,
  [TOUR_DAY_SLUGS.outcome]: TourOutcomePage,
  [TOUR_DAY_SLUGS.noShow]: TourNoShowPage,
  [TOUR_DAY_SLUGS.exception]: TourExceptionPage,
  [TOUR_DAY_SLUGS.messages]: TourMessagesPage,
  [TOUR_DAY_SLUGS.closeout]: TourCloseoutPage,
}

const MANAGER_PAGES: Readonly<Record<string, () => ReactElement>> = {
  [MANAGER_SLUGS.funnel]: ManagerFunnelPage,
  [MANAGER_SLUGS.coverage]: ManagerCoveragePage,
  [MANAGER_SLUGS.conversion]: ManagerConversionPage,
  [MANAGER_SLUGS.response]: ManagerResponsePage,
  [MANAGER_SLUGS.capacity]: ManagerCapacityPage,
  [MANAGER_SLUGS.fallout]: ManagerFalloutPage,
  [MANAGER_SLUGS.offers]: ManagerOffersPage,
  [MANAGER_SLUGS.sources]: ManagerSourcesPage,
  [MANAGER_SLUGS.peers]: ManagerPeersPage,
  [MANAGER_SLUGS.findings]: ManagerFindingsPage,
  [MANAGER_SLUGS.plans]: ManagerPlansPage,
  [MANAGER_SLUGS.brief]: ManagerBriefPage,
}

const MARKETING_PAGES: Readonly<Record<string, () => ReactElement>> = {
  [MARKETING_SLUGS.content]: MarketingContentPage,
  [MARKETING_SLUGS.registry]: MarketingRegistryPage,
  [MARKETING_SLUGS.landing]: MarketingLandingPageBuilder,
  [MARKETING_SLUGS.spend]: MarketingSpendPage,
  [MARKETING_SLUGS.quality]: MarketingQualityPage,
  [MARKETING_SLUGS.experiments]: MarketingExperimentsPage,
  [MARKETING_SLUGS.listings]: MarketingListingsPage,
  [MARKETING_SLUGS.referral]: MarketingReferralPage,
  [MARKETING_SLUGS.reputation]: MarketingReputationPage,
  [MARKETING_SLUGS.preferences]: MarketingPreferencesPage,
  [MARKETING_SLUGS.calendar]: MarketingCalendarPage,
  [MARKETING_SLUGS.pack]: MarketingPackPage,
}

/** A page that draws real data (FAM2: the Documents tab; FAM3: the Money tab; FAM4: the Move-in tab). Every other page still shows its plan. */
function LivePage({ page, app, party }: { page: string; app: string; party: boolean }) {
  const Application = app === 'leasing' ? (party ? PARTY_PAGES : APPLICATION_PAGES)[page] : undefined
  if (Application) return <Application />
  const Desk = app === 'leasing' ? DESK_PAGES[page] : undefined
  if (Desk) return <Desk />
  const TourDayPage = app === 'leasing' ? TOUR_DAY_PAGES[page] : undefined
  if (TourDayPage) return <TourDayPage />
  const Manager = app === 'leasing' ? MANAGER_PAGES[page] : undefined
  if (Manager) return <Manager />
  const Marketing = app === 'leasing' ? MARKETING_PAGES[page] : undefined
  if (Marketing) return <Marketing />
  if (app === 'leasing' && page === 'self') return <LeasingSelfGuidedPage />
  const Support = app === 'leasing' ? SUPPORT_PAGES[page] : undefined
  if (Support) return <Support />
  if (app === 'leasing' && page === 'share') return <LeasingSharePage />
  if (app === 'leasing' && page === 'saved') return <LeasingSavedPage />
  if (app === 'leasing' && page === 'apply') return <LeasingApplyPage />
  if (app === 'leasing') return page === 'book' ? <LeasingTourPage /> : page === 'person' ? <LeasingPersonPage /> : <LeasingQuestionsPage />
  if (app === 'crew') return page === 'batches' ? <CrewBatchesPage /> : page === 'schedule' ? <CrewSchedulePage /> : <CrewQueuePage />
  const sharing = sharingViewOf(page)
  if (sharing) return <FamilySharingPage view={sharing} />
  const supporter = supporterViewOf(page)
  if (supporter) return <FamilySupporterPage view={supporter} />
  const delegate = delegateViewOf(page)
  if (delegate) return <FamilyDelegatePage view={delegate} />
  const guaranty = guarantyViewOf(page)
  if (guaranty) return <FamilyGuarantyRecordPage view={guaranty} />
  const payer = payerViewOf(page)
  if (payer) return <FamilyPayerPage view={payer} />
  if (page === 'tasks') return <FamilyTasksPage />
  if (page === 'guaranty') return <FamilyGuarantyPage />
  if (page === 'charges') return <FamilyChargesPage />
  if (page === 'pay') return <FamilyPayPage />
  if (page === 'arrival') return <FamilyArrivalPage />
  if (page === 'checklist') return <FamilyChecklistPage />
  if (page === 'notices') return <FamilyNoticesPage />
  return <FamilyInsurancePage />
}

/** Any page below the app's own address: /app/<tab> and /app/<tab>/<page>, or a page of the Home tab (/app/<page>). */
export default function ConstituentTabPage() {
  const { app, profile } = useConstituent()
  const { tab: tabParam, page: pageParam } = useParams()
  const home = homeTab(app, profile)
  // A page of the Home tab other than its first lives at /app/<page>.
  if (!pageParam && home.pages.some((p, i) => i > 0 && p.key === tabParam)) return <ConstituentHome pageKey={tabParam} />
  const tab = findTab(app, tabParam)
  if (!tab || tab.key === 'home' || tab.key === 'me') return <NotFound />
  if (!canReachTab(profile, tab.key)) return <Locked tab={tab} />
  const pages = pagesFor(profile, tab)
  const page = pageParam ? pages.find((p) => p.key === pageParam) : pages[0]
  if (!page) return pageParam && tab.pages.some((p) => p.key === pageParam) ? <Locked tab={tab} /> : <NotFound />
  const landing = page.key === pages[0]?.key
  return (
    <>
      <PageHeader title={landing ? tab.label : page.label} subtext={tab.blurb} icon={constituentTabIcon(app.id, tab.key)} back={!landing} tipId={tipKey(app, profile.code, tab.key, page.key)} />
      <div className="page">
        <SubNav app={app} tab={tab} pages={pages} current={page.key} />
        {app.id === 'crew' && <CrewFlowPicture page={page.key} />}
        {app.id === 'connect' && <ConnectFlowPicture page={page.key} />}
        {app.base === LIVING_HOUSEHOLD_APP.base ? <HouseholdPage source={page.source} /> : app.base === LIVING_TEAM_APP.base && page.source.startsWith('LV05-') ? <DeskPage feature={page.source} /> : app.base === LIVING_TEAM_APP.base && page.source.startsWith('LV03-') ? <AssistantPage feature={page.source} /> : app.base === LIVING_TEAM_APP.base && page.source.startsWith('LV04-') ? <LivingManagerPage feature={page.source} /> : !app.base && isLivePage(app.id, tab.key, page.key) && (tab.key !== 'application' || profile.code === 'applicant' || PARTY_PROFILES.has(profile.code)) ? <LivePage page={page.key} app={app.id as AppId} party={PARTY_PROFILES.has(profile.code)} /> : <PagePlan page={page} />}
      </div>
    </>
  )
}
