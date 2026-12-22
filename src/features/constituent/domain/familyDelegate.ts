import { FAMILY_PERSONA_TABS } from './familyPersonas'

/** The move-in delegate's pages and the Contacts pages (FAM8): which catalogue pages draw real data, the fixed guides and contacts, and the words. Framework-free. */

export type DelegateView = 'arrival' | 'checklist' | 'pickup' | 'guide' | 'status' | 'verification' | 'notices' | 'delay' | 'help' | 'receipt'

const VIEWS: Readonly<Record<string, DelegateView>> = {
  'FA04-02': 'arrival', 'FA04-03': 'checklist', 'FA04-04': 'pickup', 'FA04-05': 'guide', 'FA04-06': 'status',
  'FA04-07': 'verification', 'FA04-08': 'notices', 'FA04-09': 'delay', 'FA04-10': 'help', 'FA04-12': 'receipt',
}

const PAGES = FAMILY_PERSONA_TABS.flatMap((t) => t.pages.flatMap((p) => (VIEWS[p.source] ? [{ key: p.key, path: `family/${t.key}/${p.key}`, view: VIEWS[p.source]! }] : [])))

export const DELEGATE_LIVE_PAGES: readonly string[] = PAGES.map((p) => p.path)

export const delegateViewOf = (page: string): DelegateView | undefined => PAGES.find((p) => p.key === page)?.view

/** The two pages an emergency contact also has, by page key. */
export const CONTACT_PAGE_KEYS: readonly string[] = PAGES.filter((p) => p.view === 'verification' || p.view === 'notices').map((p) => p.key)

/** Fixed travel and logistics guidance. It names no resident and no real company. */
export const DELEGATE_GUIDES: readonly { title: string; points: readonly string[] }[] = [
  { title: 'Before you set out', points: ['Check the appointment and the arrival notices again that morning.', 'Allow extra time: unloading bays fill up on move-in days.', 'Bring photo identification.'] },
  { title: 'Unloading', points: ['Use the loading area named in the notices, and only for unloading.', 'Do not leave belongings unattended in a lobby or corridor.', 'Move the car to longer-stay parking when the bay time is up.'] },
]

/** Who to ask, and when to go further. Roles only: every contact here is fictional. */
export const HELP_CONTACTS: readonly { who: string; when: string; escalate: string }[] = [
  { who: 'Front desk', when: 'Arrival, parking, unloading and collecting something the resident named.', escalate: 'If the desk cannot help, ask for the community manager on duty.' },
  { who: 'The resident', when: 'Changing the appointment, what you have been asked to do, and how long your access lasts.', escalate: 'Only the resident can change these.' },
  { who: 'Emergency services', when: 'Someone is in immediate danger.', escalate: 'Call 911 or your local emergency number. This app is not dispatch.' },
]

export const clockTime = (minute: number) => `${String(Math.floor(minute / 60)).padStart(2, '0')}:${String(minute % 60).padStart(2, '0')}`

/** "09:05" from a time input, as minutes after midnight; null when it is not a time. */
export function minuteOf(value: string): number | null {
  const m = /^([01]\d|2[0-3]):([0-5]\d)$/.exec(value)
  return m ? Number(m[1]) * 60 + Number(m[2]) : null
}

export const PICKUP_STATE: Readonly<Record<string, { label: string; tone: string }>> = {
  OPEN: { label: 'Waiting', tone: 'watch' }, RELEASED: { label: 'Handed over', tone: 'good' }, EXPIRED: { label: 'Out of date', tone: 'neutral' },
}
