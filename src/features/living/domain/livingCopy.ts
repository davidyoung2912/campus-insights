import type { CompanionPose } from '../../../shared/ui/companionPoses'
import type { LivingProfileData } from '../../../shared/api/types'
import { longDate, whenPhrase } from './livingNav'

/**
 * The words Campus Living keeps in data (framework-free). Only what is built or planned is described; a page that is not built says so. Every person, building and date is fictional.
 */

/** The six lease phases, by the code the server uses. Kept in step with `LivingStageCatalog.cs` by `src/gates/living.test.ts`. */
export const STAGE_LABELS: Readonly<Record<string, string>> = {
  PRE_ARRIVAL: 'Pre-Arrival',
  MOVE_IN: 'Move-In',
  DAILY: 'Daily Routine',
  COMMUNITY: 'Community',
  RENEWAL: 'Renewal',
  MOVE_OUT: 'Move-Out',
}

/** Hudson's pose on Home for each phase. */
export const STAGE_POSE: Readonly<Record<string, CompanionPose>> = {
  PRE_ARRIVAL: 'box',
  MOVE_IN: 'keys',
  DAILY: 'relaxed',
  COMMUNITY: 'celebrate',
  RENEWAL: 'calendar',
  MOVE_OUT: 'checklist',
}

/** What each page will do once it is built, by page key. Shown on the "not built yet" page and in Help. */
export const PAGE_BLURBS: Readonly<Record<string, string>> = {
  readiness: 'Your move-in checklist: what is done, what is left and by when.',
  documents: 'The documents to read and sign, and where each one stands.',
  insurance: 'Whether your renter insurance and guarantor are in place.',
  introductions: 'Meet the people you will share your home with.',
  packing: 'Agree who brings what, so you do not buy two of everything.',
  'move-in-slot': 'Choose the time you collect your keys and move in.',
  'fast-pass': 'A pass for a quicker move-in at the door.',
  parking: 'Your parking permit and where to use it.',
  countdown: 'The days left until you move in.',
  inspection: 'Record the condition of your home on day one, room by room, with photos.',
  'first-48-hours': 'The things to know in your first two days: Wi-Fi, trash, mail and amenities.',
  pulse: 'A short check on how settling in is going.',
  keys: 'Your keys and door access.',
  contacts: 'Who to call in the building, and when.',
  balance: 'What you owe, what you paid and a hand-off to pay. Campus Living never takes your card.',
  report: 'Report a problem in your home with a photo.',
  track: 'Follow a repair from request to done.',
  rate: 'Tell us how a repair went.',
  packages: 'Packages waiting for you at the front desk.',
  guests: 'Guest passes for visitors.',
  amenities: 'Book a study room, the gym or the laundry.',
  events: 'Events in your building and on campus, with one-tap replies.',
  agreement: 'Your roommate agreement, written together.',
  chores: 'Who does what, and when.',
  bills: 'Splitting shared bills fairly.',
  announcements: 'Notices from your building.',
  board: 'A noticeboard for your neighbours.',
  clubs: 'Clubs and groups to join.',
  'your-offer': 'Your renewal offer, the date it closes and a way to answer.',
  sync: 'See what your roommates have decided.',
  options: 'Compare staying, moving to another home or upgrading.',
  'self-audit': 'A checklist to leave your home right, with photos and the key return.',
  tracker: 'Follow your deposit from move-out to refund.',
  forwarding: 'Where to send your deposit and any last post.',
  donations: 'Drop off what you are not taking with you.',
  'final-bills': 'The last bills to settle before you go.',
  farewell: 'A last word from your building.',
}

export type FactKey = 'home' | 'moveIn' | 'moveInCountdown' | 'leaseEnd' | 'leaseCountdown'

/** What a preview page says it will do, plus which of the resident's own dates (from the server) it shows. */
export interface PreviewSpec {
  subtext: string
  intro: string
  willDo: readonly string[]
  facts: readonly FactKey[]
  pose: CompanionPose
}

/** The six read-only previews (one per phase), by page key. Nothing on them is saved or sent. */
export const PREVIEWS: Readonly<Record<string, PreviewSpec>> = {
  readiness: {
    subtext: 'Everything to do before you move in',
    intro: 'This page will hold your move-in checklist, so you always know what is done and what is next.',
    willDo: ['List each item with its due date and whether it is done', 'Show the documents to sign and where to sign them', 'Show your insurance and guarantor status in one line'],
    facts: ['home', 'moveIn', 'moveInCountdown'],
    pose: 'checklist',
  },
  inspection: {
    subtext: 'Record how your home looks on day one',
    intro: 'This page will walk you through your home room by room, so the condition on the day you arrive is written down.',
    willDo: ['List each room to photograph and describe', 'Keep your notes and photos with the date', 'Give you and the building the same report'],
    facts: ['home', 'moveIn'],
    pose: 'keys',
  },
  balance: {
    subtext: 'What you owe and how to pay it',
    intro: 'This page will show your balance and your ledger, and hand you over to pay. Campus Living never takes your card details.',
    willDo: ['Show your balance and the next date it is due', 'List each charge and payment', 'Open the payment page of the building\'s payment provider'],
    facts: ['home'],
    pose: 'calendar',
  },
  events: {
    subtext: 'What is on in your building and on campus',
    intro: 'This page will list events near you and let you answer with one tap.',
    willDo: ['List upcoming events in your building and on campus', 'Let you say yes, maybe or no', 'Collect the ones you said yes to in one calendar'],
    facts: ['home'],
    pose: 'celebrate',
  },
  'your-offer': {
    subtext: 'Stay, switch or go',
    intro: 'This page will show your renewal offer and give you a clear way to answer before it closes.',
    willDo: ['Show your offer and the date it closes', 'Let you accept, decline or ask a question', 'Show what your roommates have decided'],
    facts: ['home', 'leaseEnd', 'leaseCountdown'],
    pose: 'calendar',
  },
  'self-audit': {
    subtext: 'Leave your home right',
    intro: 'This page will give you a checklist for moving out, so nothing surprises you when your deposit is settled.',
    willDo: ['List what to check in each room', 'Keep photos of the condition you leave it in', 'Record the return of your keys'],
    facts: ['home', 'leaseEnd', 'leaseCountdown'],
    pose: 'checklist',
  },
}

export interface Fact { label: string; value: string }

/** The resident's own details a preview shows, as label and value, from what the server sent. */
export function previewFacts(keys: readonly FactKey[], p: LivingProfileData): Fact[] {
  const make: Record<FactKey, Fact> = {
    home: { label: 'Your home', value: `${p.propertyName}, unit ${p.unitCode}` },
    moveIn: { label: 'Move-in date', value: longDate(p.moveInDate) },
    moveInCountdown: { label: 'Move-in', value: whenPhrase(p.daysToMoveIn) },
    leaseEnd: { label: 'Lease ends', value: longDate(p.leaseEnd) },
    leaseCountdown: { label: 'Lease end', value: whenPhrase(p.daysToLeaseEnd) },
  }
  return keys.map((k) => make[k])
}

/** The line every preview and "not built yet" page carries, so nothing looks like it works when it does not. */
export const PREVIEW_NOTE = 'This is a preview of a page that is not working yet. Nothing you do here is saved or sent.'
export const PLANNED_NOTE = 'This page is not built yet. It is listed so you can see where it will be.'

const FIXED_HELP: Readonly<Record<string, string>> = {
  '/living': 'Home shows where you are in your lease and opens the tabs for that phase.',
  '/living/welcome': 'This introduces your current lease phase: what is happening, what you need and which pages help. It is shown once for each phase, and you can open it again from Me.',
  '/living/me': 'Me holds your details, your display settings and the way to sign out.',
  '/living/me/settings': 'Display settings change the text size, colours and motion on this device only.',
  '/living/me/sections': 'All sections lists every page you can open, and says which ones are not built yet.',
  '/living/me/notifications': 'How you are told lets you choose how updates reach you and when. It also shows what would have been sent, which is nothing in this demonstration.',
  '/living/updates': 'Updates lists what the building has said to you or asked of you. Things that need you come first.',
}

/** What this page is for: a fixed line for the frame's own pages, else the page's own description. */
export const helpFor = (pathname: string, pageKey: string | undefined): string =>
  FIXED_HELP[pathname] ?? (pathname.startsWith('/living/updates/') ? UPDATE_HELP : undefined) ?? (pageKey ? PAGE_BLURBS[pageKey] : undefined) ?? 'This page is part of your current lease phase.'

const UPDATE_HELP = 'This is one update. Opening it only marks it as opened. To confirm something you must tick the box yourself, and you can always say you do not agree.'
