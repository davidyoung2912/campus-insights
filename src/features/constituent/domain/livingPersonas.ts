import { PREVIEW_FEATURES } from '../../../domain/constituentApps/preview/features'
import { page, type AppDef, type ProfileDef, type TabArea, type TabDef } from '../../../domain/constituentApps/types'

/**
 * Campus Living's personas beyond the resident (docs/campus-living-personas-plan.md, LVP1): their menus and words. Each page is one ranked feature of the persona
 * catalogue, with its text taken from it, and stays a placeholder until the phase that builds it. A roommate and the community's staff are two different access domains,
 * so they are two small apps under /living, both drawn by the constituent frame. The server's catalogue (ConstituentCatalog.cs) decides which tabs a relationship
 * reaches; a gate keeps the two in step.
 */

/** The phase that builds each persona's features. */
export const LIVING_PERSONA_PHASES = { LV02: 'LVP3', LV05: 'LVP4', LV03: 'LVP5', LV04: 'LVP6' } as const

const slug = (title: string) => title.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')

function tab(code: keyof typeof LIVING_PERSONA_PHASES, key: string, label: string, area: TabArea, blurb: string, features: readonly number[]): TabDef {
  return {
    key, label, area, blurb,
    pages: features.map((n) => {
      const [title, intro, willDo] = PREVIEW_FEATURES[code]![n - 1]!
      return page(slug(title), title, intro, willDo, LIVING_PERSONA_PHASES[code], `${code}-${String(n).padStart(2, '0')}`, 'idea')
    }),
  }
}

const HOME: TabDef = {
  key: 'home', label: 'Home', area: 'blue', blurb: 'Your role and where to look.',
  pages: [page('home', 'Home', 'Your role and your sections.', ['See what your role includes', 'Open the sections your role includes'], 'LVP1', 'LV02-01', 'wave')],
}
const ME: TabDef = {
  key: 'me', label: 'Me', area: 'plum', blurb: 'Your role and settings.',
  pages: [page('me', 'Me', 'Your role and your display settings.', ['Show what your role includes', 'Change how the app looks'], 'LVP1', 'LV02-11', 'wave')],
}

const SIGNED_IN = 'You are signed in with a demonstration account, and nothing is sent or connected to a real system.'
const profile = (p: Omit<ProfileDef, 'lockedCards' | 'lockedNote'>): ProfileDef => ({ ...p, lockedCards: [], lockedNote: 'This is not part of your role in Campus Living.' })

export const LIVING_HOUSEHOLD_APP: AppDef = {
  id: 'living', base: '/living/household', publicEntry: false, relationshipHeading: 'Your role',
  homeIntro: `You share a home and coordinate what the household chooses to share. ${SIGNED_IN}`,
  summary: ['Coordinate shared living without seeing another person’s private account.'],
  today: 'The account is real and its pages work on demonstration data.',
  tabs: [
    HOME,
    tab('LV02', 'household', 'Household', 'teal', 'Membership, what is shared and messages.', [1, 2, 10]),
    tab('LV02', 'together', 'Together', 'gold', 'Board, requests and bookings.', [3, 4, 5]),
    tab('LV02', 'arrival', 'Move-in', 'pink', 'Arrival, room condition, guide and notices.', [6, 7, 8, 9]),
    tab('LV02', 'privacy', 'Privacy', 'blue', 'Controls and leaving.', [11, 12]),
    ME,
  ],
  profiles: [
    profile({ code: 'roommate', name: 'Roommate', story: 'Shares the home, not the account', tabs: ['household', 'together', 'arrival', 'privacy'],
      welcome: { intro: 'You share the home with a resident and coordinate what the household chooses to share.', firstSteps: ['Check your household', 'See what is shared with you', 'Read the building notices'] },
      goals: ['Sort out shared living', 'Keep private things private', 'Know what is happening'],
      includes: ['The household details and tasks shared with you'], excludes: ['Another person’s lease, payments or messages'] }),
  ],
}

export const LIVING_TEAM_APP: AppDef = {
  id: 'living', base: '/living/team', publicEntry: false, relationshipHeading: 'Your role',
  homeIntro: `You work for the property’s Campus Living team, at the properties assigned to you. ${SIGNED_IN}`,
  summary: ['Look after the resident experience with only the information each role needs.'],
  today: 'The front desk, community assistant and community manager pages work on demonstration data.',
  tabs: [
    HOME,
    tab('LV03', 'shift', 'Shift', 'teal', 'Staff mode, schedule and duties.', [1, 2, 3]),
    tab('LV03', 'events', 'Events', 'gold', 'Setup, check-in and announcements.', [4, 5, 7]),
    tab('LV03', 'field', 'Field', 'pink', 'Inspections, concerns and drafts.', [6, 8, 10]),
    tab('LV03', 'handoff', 'Handoff', 'blue', 'Review, training and offboarding.', [9, 11, 12]),
    tab('LV04', 'content', 'Content', 'teal', 'Directory, calendar and communications.', [1, 2, 7, 8]),
    tab('LV04', 'service', 'Service', 'gold', 'Amenities, recovery and patterns.', [3, 4, 9, 10]),
    tab('LV04', 'community', 'Community', 'pink', 'Pulse, staff tasks and updates.', [5, 6, 11]),
    tab('LV04', 'performance', 'Performance', 'blue', 'How the experience is doing.', [12]),
    tab('LV05', 'desk', 'Desk', 'teal', 'Queue, lookup and triage.', [1, 2, 5]),
    tab('LV05', 'packages', 'Packages', 'gold', 'Packages, guests and amenities.', [3, 4, 8]),
    tab('LV05', 'requests', 'Requests', 'pink', 'Requests, notices, after hours and callbacks.', [6, 7, 9, 10]),
    tab('LV05', 'log', 'Handoff', 'blue', 'Shift handoff and desk summary.', [11, 12]),
    ME,
  ],
  profiles: [
    profile({ code: 'community_assistant', name: 'Community assistant', story: 'Works shifts, events and common areas', tabs: ['shift', 'events', 'field', 'handoff'],
      welcome: { intro: 'You work shifts, events and common areas, in a staff account kept apart from any resident account.', firstSteps: ['Check your shift and tasks', 'Prepare the next event', 'Hand off to your supervisor'] },
      goals: ['Do the shift well', 'Escalate the right way', 'Keep staff and resident life apart'],
      includes: ['Your assigned property, shifts and tasks'], excludes: ['Professional case records', 'Other residents’ private details'] }),
    profile({ code: 'community_manager', name: 'Community manager', story: 'Owns the resident experience', tabs: ['content', 'service', 'community', 'performance'],
      welcome: { intro: 'You own communications, programmes, amenities and service recovery for your properties.', firstSteps: ['Open the service recovery queue', 'Check this week’s calendar', 'Review issue patterns'] },
      goals: ['A coherent experience', 'Friction fixed quickly', 'Participation that grows'],
      includes: ['Resident-experience settings and records for your properties', 'Explore your data: service requests, events and amenity use, from Home'], excludes: ['Resident cases not assigned to you', 'Finance and lease records'] }),
    profile({ code: 'front_desk', name: 'Front desk coordinator', story: 'Staffs the service desk', tabs: ['desk', 'packages', 'requests', 'log'],
      welcome: { intro: 'You answer questions, take in packages and route requests with the least private information needed.', firstSteps: ['Open the start-of-shift queue', 'Log packages', 'Read the outage board'] },
      goals: ['Quick answers', 'Nothing lost', 'Privacy protected'],
      includes: ['Your desk queue, package and visitor tasks and a limited lookup'], excludes: ['Lease, payment and incident records', 'Resident messages'] }),
  ],
}
