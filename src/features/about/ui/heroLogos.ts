import type { AppId } from '../../../shared/product/product'
import overviewLogo from '../../../assets/logos/campus-insights-overview-logo.webp'
import storyLogo from '../../../assets/logos/story-logo.webp'
import architectureLogo from '../../../assets/logos/architecture-logo.webp'
import intelligenceLogo from '../../../assets/logos/intelligence-logo.webp'
import entrataLogo from '../../../assets/logos/entrata-logo.webp'
import products from '../../../assets/logos/products-logo.webp'
import tools from '../../../assets/logos/tools-logo.webp'
import insightCharts from '../../../assets/logos/insight-charts-logo.webp'
import mycroft from '../../../assets/logos/mycroft-logo.webp'
import winston from '../../../assets/logos/winston-logo.webp'
import teamwork from '../../../assets/logos/teamwork-logo.webp'
import roles from '../../../assets/logos/roles-logo.webp'
import value from '../../../assets/logos/value-logo.webp'
import tryIt from '../../../assets/logos/try-it-logo.webp'
import trust from '../../../assets/logos/trust-logo.webp'
import security from '../../../assets/logos/security-logo.webp'
import insightsStatus from '../../../assets/logos/campus-insights-status-logo.webp'
import welcomeHome from '../../../assets/logos/welcome-home-logo.webp'
import livingStatus from '../../../assets/logos/campus-living-status-logo.webp'
import livingPrivacy from '../../../assets/logos/campus-living-privacy-logo.webp'
import livingTry from '../../../assets/logos/campus-living-try-it-logo.webp'
import community from '../../../assets/logos/community-logo.webp'
import moveOut from '../../../assets/logos/move-out-logo.webp'
import guarantors from '../../../assets/logos/parents-guarantors-logo.webp'
import moveIn from '../../../assets/logos/move-in-logo.webp'
import maintenance from '../../../assets/logos/maintenance-logo.webp'
import mailPackages from '../../../assets/logos/mail-packages-logo.webp'
import hereForYou from '../../../assets/logos/here-for-you-logo.webp'
import readyToRoll from '../../../assets/logos/ready-to-roll-logo.webp'
import findYourPlace from '../../../assets/logos/find-your-place-logo.webp'
import betterTogether from '../../../assets/logos/better-together-logo.webp'
import familyYourRelationship from '../../../assets/logos/family-your-relationship-logo.webp'
import familyTasksDocuments from '../../../assets/logos/family-tasks-documents-logo.webp'
import familyChargesPaying from '../../../assets/logos/family-charges-paying-logo.webp'
import familyMoveInNotices from '../../../assets/logos/family-move-in-notices-logo.webp'
import crewWorkQueue from '../../../assets/logos/crew-work-queue-logo.webp'
import crewInTheField from '../../../assets/logos/crew-in-the-field-logo.webp'
import crewReviewTurnCrews from '../../../assets/logos/crew-review-turn-crews-logo.webp'
import crewScorecards from '../../../assets/logos/crew-scorecards-logo.webp'
import leasingBrowseCompare from '../../../assets/logos/leasing-browse-compare-logo.webp'
import leasingTours from '../../../assets/logos/leasing-tours-logo.webp'
import leasingQuestionsHandoff from '../../../assets/logos/leasing-questions-handoff-logo.webp'
import leasingSaveApply from '../../../assets/logos/leasing-save-apply-logo.webp'
import connectAgreementsAccess from '../../../assets/logos/connect-agreements-access-logo.webp'
import connectScorecardsReports from '../../../assets/logos/connect-scorecards-reports-logo.webp'
import connectObligationsEvidence from '../../../assets/logos/connect-obligations-evidence-logo.webp'
import connectEvidenceRoomNotices from '../../../assets/logos/connect-evidence-room-notices-logo.webp'

import capitalMark from '../../../assets/logos/campus-capital-logo.webp'
import capitalAccess from '../../../assets/logos/capital-access-logo.svg'
import capitalReporting from '../../../assets/logos/capital-reporting-logo.svg'
import capitalActivity from '../../../assets/logos/capital-activity-logo.svg'
import capitalOversight from '../../../assets/logos/capital-oversight-logo.svg'
import projectsMark from '../../../assets/logos/campus-projects-logo.webp'
import projectsGovernance from '../../../assets/logos/projects-governance-logo.svg'
import projectsControls from '../../../assets/logos/projects-controls-logo.svg'
import projectsHandover from '../../../assets/logos/projects-handover-logo.svg'
import projectsLifecycle from '../../../assets/logos/projects-lifecycle-logo.svg'
import talentMark from '../../../assets/logos/campus-talent-logo.webp'
import talentOnboarding from '../../../assets/logos/talent-onboarding-logo.svg'
import talentLearning from '../../../assets/logos/talent-learning-logo.svg'
import talentWorkforce from '../../../assets/logos/talent-workforce-logo.svg'
import talentPrivacy from '../../../assets/logos/talent-privacy-logo.svg'
import marketplaceMark from '../../../assets/logos/campus-marketplace-logo.webp'
import marketplaceCatalog from '../../../assets/logos/marketplace-catalog-logo.svg'
import marketplaceOrders from '../../../assets/logos/marketplace-orders-logo.svg'
import marketplaceProviders from '../../../assets/logos/marketplace-providers-logo.svg'
import marketplaceSupport from '../../../assets/logos/marketplace-support-logo.svg'
import safetyMark from '../../../assets/logos/campus-safety-logo.webp'
import safetyPrepare from '../../../assets/logos/safety-prepare-logo.svg'
import safetyReport from '../../../assets/logos/safety-report-logo.svg'
import safetyRespond from '../../../assets/logos/safety-respond-logo.svg'
import safetyPrevent from '../../../assets/logos/safety-prevent-logo.svg'

/** The badge each About page shows in its banner, chosen by page. Campus Living pages with no matching badge keep Hudson in a pose. */
export const HERO_LOGOS = {
  overview: overviewLogo, story: storyLogo, architecture: architectureLogo, intelligence: intelligenceLogo, entrata: entrataLogo, product: products, tools, mycroft, charts: insightCharts, assistant: winston, together: teamwork, roles, value, demo: tryIt, trust, security, status: insightsStatus,
  livingOverview: welcomeHome, livingJourney: moveIn, livingFix: maintenance, livingLoop: mailPackages,
  family: hereForYou, crew: readyToRoll, leasing: findYourPlace, connect: betterTogether,
  capital: capitalMark, projects: projectsMark, talent: talentMark, marketplace: marketplaceMark, safety: safetyMark,
  livingCommunity: community, livingRenew: moveOut, livingGuarantors: guarantors, livingTry, livingPrivacy, livingStatus,
} as const

/** The badge of each constituent and proposed app's product page, by app and page path. */
export const PRODUCT_LOGOS: Readonly<Record<AppId, Readonly<Record<string, string>>>> = {
  family: { relationships: familyYourRelationship, tasks: familyTasksDocuments, money: familyChargesPaying, movein: familyMoveInNotices },
  crew: { queue: crewWorkQueue, field: crewInTheField, review: crewReviewTurnCrews, scorecards: crewScorecards },
  leasing: { browse: leasingBrowseCompare, tours: leasingTours, ask: leasingQuestionsHandoff, apply: leasingSaveApply },
  capital: { access: capitalAccess, reporting: capitalReporting, activity: capitalActivity, oversight: capitalOversight },
  projects: { governance: projectsGovernance, controls: projectsControls, handover: projectsHandover, lifecycle: projectsLifecycle },
  talent: { onboarding: talentOnboarding, learning: talentLearning, workforce: talentWorkforce, privacy: talentPrivacy },
  marketplace: { catalog: marketplaceCatalog, orders: marketplaceOrders, providers: marketplaceProviders, support: marketplaceSupport },
  safety: { prepare: safetyPrepare, report: safetyReport, respond: safetyRespond, prevent: safetyPrevent },
  connect: { agreements: connectAgreementsAccess, measures: connectScorecardsReports, obligations: connectObligationsEvidence, room: connectEvidenceRoomNotices },
}
