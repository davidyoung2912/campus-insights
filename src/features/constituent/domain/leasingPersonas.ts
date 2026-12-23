import { PREVIEW_FEATURES } from '../../../domain/constituentApps/preview/features'
import { page, type ProfileDef, type TabArea, type TabDef } from '../../../domain/constituentApps/types'

/**
 * The six Campus Leasing personas with accounts beyond the visitor and verified prospect (docs/campus-leasing-personas-plan.md, LSG8): their menus and words. Each page is one
 * ranked feature of the persona catalogue, with its text taken from it, and stays a placeholder until the phase that builds it. The server's catalogue (ConstituentCatalog.cs)
 * decides which tabs a relationship reaches; a gate keeps the two in step.
 */

/** The phase that builds each persona's feature: the applicant's are split across two phases, every other persona has one. */
export const featurePhase = (code: string, n: number): string =>
  code === 'LE02' ? ([5, 9, 10, 12].includes(n) ? 'LSG11' : 'LSG10') : { LE03: 'LSG12', LE04: 'LSG13', LE05: 'LSG14', LE06: 'LSG15', LE07: 'LSG16' }[code]!

const slug = (title: string) => title.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')

function tab(code: string, key: string, label: string, area: TabArea, blurb: string, features: readonly number[]): TabDef {
  return {
    key, label, area, blurb,
    pages: features.map((n) => {
      const [title, intro, willDo] = PREVIEW_FEATURES[code]![n - 1]!
      return page(slug(title), title, intro, willDo, featurePhase(code, n), `${code}-${String(n).padStart(2, '0')}`, 'idea')
    }),
  }
}

export const LEASING_PERSONA_TABS: readonly TabDef[] = [
  tab('LE02', 'application', 'Application', 'blue', 'Your application, documents, status and fees.', [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12]),
  tab('LE03', 'shared', 'Shared with you', 'teal', 'What the student has chosen to share.', [1, 2, 5, 6, 9]),
  tab('LE03', 'costs', 'Plan', 'gold', 'Costs, questions, travel and what comes next.', [3, 4, 7, 8, 10, 11, 12]),
  tab('LE04', 'leads', 'Leads', 'teal', 'Inbox, ownership and context.', [1, 2, 3]),
  tab('LE04', 'followup', 'Follow up', 'gold', 'Queue, timeline and next steps.', [4, 5, 9, 10]),
  tab('LE04', 'desk', 'Tours', 'pink', 'Sharing, scheduling and handoff.', [6, 7, 8]),
  tab('LE04', 'quality', 'Quality', 'blue', 'Records and coaching.', [11, 12]),
  tab('LE05', 'today', 'Today', 'teal', 'Roster, check-in, route and talking points.', [1, 2, 3, 4]),
  tab('LE05', 'access', 'Access', 'gold', 'Credentials, entry and readiness.', [5, 6, 7]),
  tab('LE05', 'outcomes', 'Outcomes', 'pink', 'Results, no-shows and exceptions.', [8, 9, 10]),
  tab('LE05', 'closeout', 'Closeout', 'blue', 'Messages and end of day.', [11, 12]),
  tab('LE06', 'funnel', 'Funnel', 'teal', 'Funnel, coverage and conversion.', [1, 2, 3]),
  tab('LE06', 'team', 'Team', 'gold', 'Response, capacity and fallout.', [4, 5, 6]),
  tab('LE06', 'offers', 'Policy', 'pink', 'Offers, sources and peers.', [7, 8, 9]),
  tab('LE06', 'recovery', 'Recovery', 'blue', 'Exceptions, plans and briefs.', [10, 11, 12]),
  tab('LE07', 'content', 'Content', 'teal', 'Listings and landing pages.', [1, 3, 7]),
  tab('LE07', 'campaigns', 'Campaigns', 'gold', 'Sources, tests, calendar and referrals.', [2, 6, 11, 8]),
  tab('LE07', 'spend', 'Spend', 'pink', 'Pacing and the executive pack.', [4, 12]),
  tab('LE07', 'audience', 'Audience', 'blue', 'Quality, reputation and preferences.', [5, 9, 10]),
]

/** A staff Home: the role and the assigned properties, with none of the public browsing pages. */
export const TEAM_HOME: TabDef = {
  key: 'home', label: 'Home', area: 'blue', blurb: 'Your role and your properties.',
  pages: [page('home', 'Home', 'Your role, your assigned properties and your sections.', ['See the properties you are assigned to', 'Open the sections your role includes'], 'LSG8', 'LE04-01', 'wave')],
}

const SIGNED_IN = 'You are signed in with a demonstration account. Nothing is sent or connected to a real system.'

type Words = Omit<ProfileDef, 'lockedNote' | 'lockedCards'>
const profile = (p: Words): ProfileDef => ({ ...p, lockedCards: [], lockedNote: 'This is not part of your role in Campus Leasing.' })

/** The pages an invited co-applicant or guarantor reaches: their own steps, never the applicant's details, messages or payments. */
const PARTY_PAGES = ['applicant-identity-verification', 'personalized-application-checklist', 'secure-document-submission-and-tracking', 'application-status-timeline',
  'missing-information-and-correction-loop', 'co-applicant-and-guarantor-invitation', 'electronic-signature-handoff', 'plain-language-terms-and-fee-explanation']

export const LEASING_PERSONA_PROFILES: readonly ProfileDef[] = [
  profile({ code: 'applicant', name: 'Applicant', story: 'Completing an application', tabs: ['application', 'apply', 'ask'],
    homeIntro: `You are completing an application and want to know what is still outstanding. ${SIGNED_IN}`,
    welcome: { intro: 'You are completing an application and want to know what is still outstanding. You see only your own tasks and the status the source system confirms.', firstSteps: ['Resume your application', 'Check what is still missing', 'Read the terms and fees'] },
    goals: ['Finish without repeating yourself', 'Know what is missing', 'Reach a lease with no surprises'],
    includes: ['Your own application tasks and confirmed status', 'Your saved places and application hand-off', 'Monthly fees on every lease, listed beside the rent', 'A group or summer stay enquiry, from Me'], excludes: ['Screening decisions and underwriting data', 'Other applicants’ information'] }),
  profile({ code: 'co_applicant', name: 'Co-applicant', story: 'Invited to someone’s application', tabs: ['application', 'ask'], pageAccess: { application: PARTY_PAGES },
    homeIntro: `You were invited to an application. You see the tasks that are yours. ${SIGNED_IN}`,
    welcome: { intro: 'You were invited to someone\'s application with your own account. You see the tasks and fields that belong to your part, never theirs.', firstSteps: ['Open Application to see your tasks', 'Check what is still missing from you', 'Ask a person if something is unclear'] },
    goals: ['Do your part', 'Know what is missing', 'Keep your own details yours'],
    includes: ['Your own tasks on the application you were invited to'], excludes: ['The main applicant’s documents and details', 'Screening decisions'] }),
  profile({ code: 'guarantor', name: 'Guarantor', story: 'Guaranteeing someone’s lease', tabs: ['application'], pageAccess: { application: PARTY_PAGES },
    homeIntro: `You were invited to guarantee a lease. You see the tasks that are yours. ${SIGNED_IN}`,
    welcome: { intro: 'You were invited to guarantee someone\'s lease, with your own account. You see your own tasks and where the application stands, never their details.', firstSteps: ['Check who you are', 'Send your proof of income', 'Sign when the lease is prepared'] },
    goals: ['Know what you are agreeing to', 'Do your part', 'Keep your own details yours'],
    includes: ['Your own tasks and the application’s status'], excludes: ['The applicant’s documents and details', 'Payments and screening'] }),
  profile({ code: 'supporter', name: 'Family supporter', story: 'Helping a student choose', tabs: ['shared', 'costs', 'ask'],
    homeIntro: `You are helping a student compare places and attend a tour. ${SIGNED_IN}`,
    welcome: { intro: 'You are helping a student compare places and attend a tour, without taking over their account. You see public information and only what the student shares.', firstSteps: ['Look at what has been shared with you', 'Read the cost guide', 'Plan the tour together'] },
    goals: ['Compare with them', 'Understand the real cost', 'Respect their privacy'],
    includes: ['Public property content and what the student shares'], excludes: ['Application status and lease documents', 'Payments and resident data'] }),
  profile({ code: 'consultant', name: 'Leasing consultant', story: 'Follows up and books tours', tabs: ['leads', 'followup', 'desk', 'quality'], team: true,
    homeIntro: 'You respond to prospects, follow up and move them towards an application. You are signed in with a demonstration account, and nothing is sent or connected to a real system.',
    welcome: { intro: 'You respond to prospects, follow up and move them towards an application, at the properties assigned to you.', firstSteps: ['Open your lead inbox', 'Work the follow-up queue', 'Confirm today’s tours'] },
    goals: ['Answer quickly', 'Never lose a lead', 'Book the right tour'],
    includes: ['Prospects and funnel state for your assigned properties', 'Recording why a lead did not go ahead, on the leasing desk'], excludes: ['Unrelated properties', 'Screening detail'] }),
  profile({ code: 'tour_coordinator', name: 'Tour coordinator', story: 'Runs tour day', tabs: ['today', 'access', 'outcomes', 'closeout'], team: true,
    homeIntro: 'You make sure each tour is safe, prepared and recorded. You are signed in with a demonstration account, and nothing is sent or connected to a real system.',
    welcome: { intro: 'You make sure each tour at your property is safe, prepared and recorded.', firstSteps: ['Check today’s roster', 'Confirm the model unit is ready', 'Record outcomes'] },
    goals: ['Every visitor expected', 'Every unit ready', 'Every outcome captured'],
    includes: ['Your tour roster and assigned visitor details'], excludes: ['Unrelated prospect records', 'Resident information'] }),
  profile({ code: 'leasing_manager', name: 'Leasing manager', story: 'Leads leasing results', tabs: ['funnel', 'team', 'offers', 'recovery'], team: true,
    homeIntro: 'You watch the funnel, the team and the plan to recover lost demand. You are signed in with a demonstration account, and nothing is sent or connected to a real system.',
    welcome: { intro: 'You watch the funnel, the team and the plan to recover lost demand across your assigned properties.', firstSteps: ['Open the funnel', 'Check response times', 'Review exceptions and any openings running late'] },
    goals: ['See where demand is lost', 'Match people to inventory', 'Prove the plan worked'],
    includes: ['Leasing data for your assigned properties and teams', 'Openings running late, with the signed beds affected', 'Explore your data: rearrange your leasing funnel, from Home'], excludes: ['Applicant-sensitive records', 'Properties outside your scope'] }),
  profile({ code: 'marketing_manager', name: 'Marketing manager', story: 'Creates qualified demand', tabs: ['content', 'campaigns', 'spend', 'audience'], team: true,
    homeIntro: `You manage property content, campaigns and lead quality. ${SIGNED_IN}`,
    welcome: { intro: 'You manage property content, campaigns and lead quality for your properties.', firstSteps: ['Check listing quality', 'Review spend and pacing', 'Look at lead quality'] },
    goals: ['Accurate listings', 'Spend that pays back', 'Qualified leads'],
    includes: ['Public listing content and campaign measures for your properties', 'Explore your data: rearrange the funnel and marketing spend, from Home'], excludes: ['Applicant screening', 'Resident private data'] }),
]
