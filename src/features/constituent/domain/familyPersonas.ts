import { PREVIEW_FEATURES } from '../../../domain/constituentApps/preview/features'
import { page, type ProfileDef, type TabArea, type TabDef } from '../../../domain/constituentApps/types'

/**
 * The family supporter and move-in delegate (docs/campus-family-personas-plan.md, FAM5): their menus and words. Each page is one ranked feature of the persona catalogue, with its text
 * taken from it, and stays a placeholder until the phase that builds it. The server's catalogue (ConstituentCatalog.cs) decides which tabs a relationship reaches.
 */

/** Sharing and access features come first (FAM6); then each persona's own pages. */
export const familyFeaturePhase = (code: string, n: number): string =>
  code === 'FA01' ? ([1, 9, 12].includes(n) ? 'FAM6' : 'FAM7') : ([1, 11].includes(n) ? 'FAM6' : 'FAM8')

const slug = (title: string) => title.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')

function tab(code: string, key: string, label: string, area: TabArea, blurb: string, features: readonly number[]): TabDef {
  return {
    key, label, area, blurb,
    pages: features.map((n) => {
      const [title, intro, willDo] = PREVIEW_FEATURES[code]![n - 1]!
      return page(slug(title), title, intro, willDo, familyFeaturePhase(code, n), `${code}-${String(n).padStart(2, '0')}`, 'idea')
    }),
  }
}

export const FAMILY_PERSONA_TABS: readonly TabDef[] = [
  tab('FA01', 'journey', 'Move-in', 'pink', 'Shared progress, arrival and family checklist.', [2, 3, 10]),
  tab('FA01', 'resources', 'Shared', 'teal', 'Reminders, guides and questions.', [4, 6, 11]),
  tab('FA01', 'contact', 'Contact', 'gold', 'Notices, preferences and help.', [5, 7, 8]),
  tab('FA01', 'sharing', 'Access', 'blue', 'Your invitation, what is shared and how it ends.', [1, 9, 12]),
  tab('FA04', 'arrival', 'Arrival', 'pink', 'Pass, tasks, pickup and travel.', [2, 3, 4, 5]),
  tab('FA04', 'contacts', 'Contacts', 'gold', 'Verification, notices and help.', [7, 8, 10]),
  tab('FA04', 'changes', 'Changes', 'teal', 'Shared status and delays.', [6, 9]),
  tab('FA04', 'pass', 'Access', 'blue', 'Invitation, expiry and receipts.', [1, 11, 12]),
]

const SIGNED_IN = 'You are signed in with a demonstration account. Nothing is sent or connected to a real system.'
const LOCKED = 'This is not part of your relationship in Campus Family.'

export const FAMILY_PERSONA_PROFILES: readonly ProfileDef[] = [
  { code: 'supporter', name: 'Family supporter', story: 'Supports, with no contract', tabs: ['journey', 'resources', 'contact', 'sharing'], lockedCards: [], lockedNote: LOCKED,
    homeIntro: `You support a student and see only what they choose to share. ${SIGNED_IN}`,
    welcome: { intro: 'You support a student and see only what they choose to share. Being family gives no access to their lease, payments, repairs or messages.', firstSteps: ['Open Access to see who invited you', 'Look at Move-in for what has been shared', 'Choose how you would like to hear'] },
    goals: ['Be reassured', 'Help with the move', 'Respect their control'],
    includes: ['Public information and what the resident shares'], excludes: ['Lease, payments, maintenance and messages', 'Anything the resident has not shared'] },
  { code: 'delegate', name: 'Move-in delegate', story: 'Helps with arrival only', tabs: ['arrival', 'contacts', 'changes', 'pass'], lockedCards: [], lockedNote: LOCKED,
    homeIntro: `The resident asked you to help with specific move-in tasks. ${SIGNED_IN}`,
    welcome: { intro: 'The resident asked you to help with specific move-in tasks. You see the appointment, tasks and notices given to you, and your access ends afterwards.', firstSteps: ['Check your appointment', 'Open your task list', 'See when your access ends'] },
    goals: ['Arrive at the right time', 'Collect only what you are allowed to', 'Stay within what was shared'],
    includes: ['The appointment, tasks and notices given to you'], excludes: ['Money, lease and maintenance records', 'Documents and signing'] },
]
