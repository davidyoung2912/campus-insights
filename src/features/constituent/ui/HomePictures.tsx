import type { ReactNode } from 'react'
import { getDelegateTasks } from '../../../shared/api/familyDelegateEndpoints'
import { getSupporterTasks } from '../../../shared/api/familySupporterEndpoints'
import type { FamilySupportTaskData } from '../../../shared/api/types'
import { APPLICATION_SLUGS } from '../domain/leasingApplication'
import { taskRailPicture as applicationRail, taskRingPicture as applicationRing } from '../domain/leasingApplicantPictures'
import { DESK_SLUGS } from '../domain/leasingDesk'
import { inboxSplitPicture, tourCalendarPicture } from '../domain/leasingDeskPictures'
import { MANAGER_SLUGS } from '../domain/leasingManager'
import { MARKETING_SLUGS } from '../domain/leasingMarketing'
import { listingRailPicture, spendBarsPicture } from '../domain/leasingMarketingPictures'
import { findingRailPicture, findingTilesPicture } from '../domain/leasingRecoveryPictures'
import { TOUR_DAY_SLUGS } from '../domain/leasingTourDay'
import { arrivalRingPicture, exceptionSplitPicture } from '../domain/leasingTourDayPictures'
import { chargeRailPicture, chargeSplitPicture } from '../domain/familyPictures'
import { taskRailPicture, taskRingPicture } from '../domain/familyGuarantorPictures'
import { supportRailPicture, supportRingPicture } from '../domain/familySharedPictures'
import { jobCalendarPicture, jobSplitPicture } from '../domain/crewMorePictures'
import { obligationRingPicture, reviewRailPicture } from '../domain/connectPictures'
import { canSeeObligations } from '../../../shared/connect/connectObligations'
import { dutyRailPicture, dutyRingPicture } from '../domain/livingAssistantPictures'
import { dutyRailPicture as managerDutyRail, dutyTilesPicture } from '../domain/livingManagerPictures'
import { callbackLanesPicture, queueLanesPicture } from '../domain/livingDeskPictures'
import { sharedDueRailPicture, sharedRingPicture } from '../domain/livingHouseholdPictures'
import { onHome, routeOfFeature, routeOfPage } from '../domain/homePictures'
import { appBase, canReachTab } from '../domain/apps'
import { LIVING_HOUSEHOLD_APP, LIVING_TEAM_APP } from '../domain/livingPersonas'
import type { PictureData } from '../../../shared/visual/logic/model'
import { useConstituent } from '../hooks/constituentContext'
import { useConnectAgreements } from '../hooks/useConnectAgreements'
import { useConnectObligations } from '../hooks/useConnectReporting'
import { useCrewJobs } from '../hooks/useCrewJobs'
import { useFamilyCharges } from '../hooks/useFamilyMoney'
import { useSupporterRead } from '../hooks/useFamilySupporter'
import { useFamilyTasks } from '../hooks/useFamilyTasks'
import { useApplicantWorkspace, usePartyWorkspace } from '../hooks/useLeasingApplication'
import { useDeskLeads, useDeskTours } from '../hooks/useLeasingDesk'
import { useManagerRecovery } from '../hooks/useLeasingManager'
import { useMarketing } from '../hooks/useLeasingMarketing'
import { useTourDay } from '../hooks/useLeasingTourDay'
import { useAssistantWorkspace } from '../hooks/useLivingAssistant'
import { useDeskWorkspace } from '../hooks/useLivingDesk'
import { useHouseholdWorkspace } from '../hooks/useLivingHousehold'
import { useLivingManagerWorkspace } from '../hooks/useLivingManager'
import { Visual } from './Visual'

/**
 * The Home pictures (docs/visual-pages-plan.md, VP12). Each reads with the query its tab page already makes and draws that page's picture, pointing at the page. A picture
 * is drawn only for a page the person may open; while a read is loading or has failed Home simply has no picture, because the tab page says why.
 */
function Shown({ id, data, to }: { id: string; data: PictureData | undefined; to: string | null }) {
  return data && to && data.marks.length > 0 ? <Visual id={id} data={onHome(data, to)} /> : null
}

function useRoute() {
  const { app, profile } = useConstituent()
  return { page: (key: string) => routeOfPage(app, profile, key), feature: (source: string) => routeOfFeature(app, profile, source), app, profile }
}

function Guarantor() {
  const { me } = useConstituent()
  const d = useFamilyTasks(me?.relationship.id).data?.data
  const to = useRoute().page('tasks')
  return <><Shown id="home-tasks-ring" data={d && taskRingPicture(d.tasks)} to={to} /><Shown id="home-tasks-rail" data={d && taskRailPicture(d.tasks, d.asOfDate)} to={to} /></>
}

function Payer() {
  const { me } = useConstituent()
  const d = useFamilyCharges(me?.relationship.id).data?.data
  const to = useRoute().page('charges')
  return <><Shown id="home-charges-split" data={d && chargeSplitPicture(d)} to={to} /><Shown id="home-charges-rail" data={d && chargeRailPicture(d)} to={to} /></>
}

/** A supporter's and a delegate's tasks: the same two pictures, from each one's own read (the cache name matches its page). */
function Helper({ name, read, pageKey }: { name: string; read: (relationshipId?: string, signal?: AbortSignal) => Promise<{ data: { shared: boolean; tasks: readonly FamilySupportTaskData[] } }>; pageKey: string }) {
  const { me } = useConstituent()
  const q = useSupporterRead(name, read as Parameters<typeof useSupporterRead<{ shared: boolean; tasks: readonly FamilySupportTaskData[] }>>[1], me?.relationship.id)
  const tasks = q.data?.shared ? q.data.tasks : undefined
  const to = useRoute().page(pageKey)
  return <><Shown id="home-helper-ring" data={tasks && supportRingPicture(tasks)} to={to} /><Shown id="home-helper-rail" data={tasks && supportRailPicture(tasks)} to={to} /></>
}

function Crew() {
  const { me } = useConstituent()
  const d = useCrewJobs(me?.relationship.id).data?.data
  const to = useRoute().page('queue')
  const jobs = d && d.jobs.length > 0 ? d : undefined
  return <><Shown id="home-jobs-calendar" data={jobs && jobCalendarPicture(jobs)} to={to} /><Shown id="home-jobs-split" data={jobs && jobSplitPicture(jobs)} to={to} /></>
}

function ApplicationPictures({ tasks }: { tasks: Parameters<typeof applicationRing>[0] | undefined }) {
  const to = useRoute().page(APPLICATION_SLUGS.checklist)
  return <><Shown id="home-application-ring" data={tasks && applicationRing(tasks)} to={to} /><Shown id="home-application-rail" data={tasks && applicationRail(tasks)} to={to} /></>
}
const Applicant = () => <ApplicationPictures tasks={useApplicantWorkspace().data?.data.tasks} />
const Party = () => <ApplicationPictures tasks={usePartyWorkspace().data?.data.tasks} />

function Consultant() {
  const leads = useDeskLeads().data?.data
  const tours = useDeskTours().data?.data
  const { page } = useRoute()
  return <><Shown id="home-desk-inbox" data={leads && inboxSplitPicture(leads.leads)} to={page(DESK_SLUGS.inbox)} /><Shown id="home-desk-tours" data={tours && tourCalendarPicture(tours)} to={page(DESK_SLUGS.tours)} /></>
}

function Coordinator() {
  const d = useTourDay('').data?.data
  const { page } = useRoute()
  return <><Shown id="home-tour-arrivals" data={d && arrivalRingPicture(d.tours)} to={page(TOUR_DAY_SLUGS.roster)} /><Shown id="home-tour-exceptions" data={d && exceptionSplitPicture(d.exceptions)} to={page(TOUR_DAY_SLUGS.exception)} /></>
}

function LeasingManagerHome() {
  const d = useManagerRecovery().data?.data
  const to = useRoute().page(MANAGER_SLUGS.findings)
  return <><Shown id="home-findings-rail" data={d && findingRailPicture(d.findings, d.today)} to={to} /><Shown id="home-findings" data={d && findingTilesPicture(d.findings)} to={to} /></>
}

function Marketer() {
  const d = useMarketing().data?.data
  const { page } = useRoute()
  return <><Shown id="home-listings" data={d && listingRailPicture(d.listings, d.today)} to={page(MARKETING_SLUGS.listings)} /><Shown id="home-spend" data={d && spendBarsPicture(d.campaigns)} to={page(MARKETING_SLUGS.spend)} /></>
}

function Roommate() {
  const d = useHouseholdWorkspace().data?.data
  const to = useRoute().page('granular-shared-household-view')
  return <><Shown id="home-shared-due" data={d && sharedDueRailPicture(d)} to={to} /><Shown id="home-shared-ring" data={d && sharedRingPicture(d)} to={to} /></>
}

function Assistant() {
  const d = useAssistantWorkspace().data?.data
  const to = useRoute().feature('LV03-03')
  return <><Shown id="home-duty-dates" data={d && dutyRailPicture(d)} to={to} /><Shown id="home-duty-ring" data={d && dutyRingPicture(d)} to={to} /></>
}

function CommunityManager() {
  const d = useLivingManagerWorkspace().data?.data
  const to = useRoute().feature('LV04-06')
  return <><Shown id="home-staff-dates" data={d && managerDutyRail(d)} to={to} /><Shown id="home-staff-duties" data={d && dutyTilesPicture(d)} to={to} /></>
}

function FrontDesk() {
  const d = useDeskWorkspace().data?.data
  const { feature } = useRoute()
  return <><Shown id="home-desk-queue" data={d && queueLanesPicture(d)} to={feature('LV05-01')} /><Shown id="home-desk-callbacks" data={d && callbackLanesPicture(d)} to={feature('LV05-10')} /></>
}

/** Campus Connect's agreements are on Me, so the Home pictures point there. Only the first agreement that carries obligations is drawn. */
function Connect() {
  const { app, profile, me } = useConstituent()
  const relationshipId = me?.relationship.id
  const d = useConnectAgreements(relationshipId).data?.data
  const owed = canReachTab(profile, 'obligations') ? d?.agreements.find(canSeeObligations) : undefined
  const obligations = useConnectObligations(owed?.id ?? '', relationshipId, !!owed).data?.data
  const first = owed ?? d?.agreements[0]
  const to = `${appBase(app)}/me`
  return <><Shown id="home-obligations" data={obligations && obligationRingPicture(obligations)} to={to} /><Shown id="home-review" data={d && first && reviewRailPicture(first, d.asOfDate)} to={to} /></>
}

const BY_ROLE: Readonly<Record<string, () => ReactNode>> = {
  'family:guarantor': Guarantor,
  'family:payer': Payer,
  'family:supporter': () => <Helper name="tasks" read={getSupporterTasks} pageKey="family-move-in-coordination-checklist" />,
  'family:delegate': () => <Helper name="delegate-tasks" read={getDelegateTasks} pageKey="assigned-logistics-task-checklist" />,
  'leasing:applicant': Applicant,
  'leasing:co_applicant': Party,
  'leasing:guarantor': Party,
  'leasing:consultant': Consultant,
  'leasing:tour_coordinator': Coordinator,
  'leasing:leasing_manager': LeasingManagerHome,
  'leasing:marketing_manager': Marketer,
  'household:roommate': Roommate,
  'team:community_assistant': Assistant,
  'team:community_manager': CommunityManager,
  'team:front_desk': FrontDesk,
}

export function HomePictures() {
  const { app, profile, signedIn } = useConstituent()
  if (!signedIn) return null
  const group = app.base === LIVING_HOUSEHOLD_APP.base ? 'household' : app.base === LIVING_TEAM_APP.base ? 'team' : app.id
  const Role = group === 'crew' ? Crew : group === 'connect' ? Connect : BY_ROLE[`${group}:${profile.code}`]
  return Role ? <Role /> : null
}
