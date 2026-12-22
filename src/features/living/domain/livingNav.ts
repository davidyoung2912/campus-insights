import type { LivingMeData, LivingPageData, LivingProfileData, LivingTabData } from '../../../shared/api/types'

/** Campus Living navigation and phase wording. Framework-free, so it runs in node tests. The server decides the tabs (`GET /living/me`); the client only reads them. */

export type LivingArea = 'blue' | 'teal' | 'pink' | 'gold' | 'plum'

export const HOME_ROUTE = '/living'
export const ME_ROUTE = '/living/me'
export const UPDATES_ROUTE = '/living/updates'

const AREAS: readonly LivingArea[] = ['blue', 'teal', 'pink', 'gold', 'plum']

/** The colour area for a tab: the server's word when the client knows it, else blue. */
export const areaOf = (tab: Pick<LivingTabData, 'area'> | undefined): LivingArea => (tab && (AREAS as readonly string[]).includes(tab.area) ? (tab.area as LivingArea) : 'blue')

/** The value for `data-area` on the frame, or undefined for blue (the default sets none). */
export const areaAttribute = (tab: Pick<LivingTabData, 'area'> | undefined): Exclude<LivingArea, 'blue'> | undefined => {
  const a = areaOf(tab)
  return a === 'blue' ? undefined : a
}

/** What the frame shows before the server has answered, or when it cannot be reached: the two tabs every resident has. */
export const FALLBACK_LIVING_TABS: readonly LivingTabData[] = [
  { key: 'home', label: 'Home', route: HOME_ROUTE, area: 'blue', pages: [] },
  { key: 'me', label: 'Me', route: ME_ROUTE, area: 'plum', pages: [] },
]

const clean = (pathname: string): string => (pathname.length > 1 ? pathname.replace(/\/+$/, '') : pathname)
const inside = (pathname: string, route: string): boolean => (route === HOME_ROUTE ? pathname === HOME_ROUTE : pathname === route || pathname.startsWith(`${route}/`))

/** The tab a path belongs to: the one with the longest matching route (Home matches `/living` only). */
export function activeTab(pathname: string, tabs: readonly LivingTabData[]): LivingTabData | undefined {
  const p = clean(pathname)
  return tabs.filter((t) => inside(p, t.route)).sort((a, b) => b.route.length - a.route.length)[0]
}

/** The page of a tab that sits at the tab's own address (what the tab opens on). */
export const landingOf = (tab: LivingTabData): LivingPageData | undefined => tab.pages.find((p) => p.route === tab.route)

/** The tab and page an address names, or null when it is not in the resident's current navigation. */
export function findPage(pathname: string, tabs: readonly LivingTabData[]): { tab: LivingTabData; page: LivingPageData } | null {
  const p = clean(pathname)
  for (const tab of tabs) {
    const page = tab.pages.find((x) => x.route === p)
    if (page) return { tab, page }
  }
  return null
}

/** Only the tabs of the lease phase, without Home and Me. */
export const phaseTabs = (tabs: readonly LivingTabData[]): LivingTabData[] => tabs.filter((t) => t.key !== 'home' && t.key !== 'me')

/** "in 12 days", "tomorrow", "today", "yesterday" or "3 days ago". */
export function whenPhrase(days: number): string {
  if (days === 0) return 'today'
  if (days === 1) return 'tomorrow'
  if (days === -1) return 'yesterday'
  return days > 0 ? `in ${days} days` : `${-days} days ago`
}

const MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']

/** "14 January 2027" from a date-only ISO string. Read by hand so the device's time zone can never move the day. */
export function longDate(iso: string): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(iso)
  if (!m) return iso
  return `${Number(m[3])} ${MONTHS[Number(m[2]) - 1] ?? ''} ${m[1]}`
}

/**
 * The one sentence under the phase name on Home. Before and just after move-in it speaks of the move-in date; after that, of the lease end. Only dates the server sent.
 */
export function phaseLine(stageCode: string, p: Pick<LivingProfileData, 'daysToMoveIn' | 'daysToLeaseEnd' | 'moveInDate' | 'leaseEnd'>): string {
  if (stageCode === 'PRE_ARRIVAL') return `You move in ${whenPhrase(p.daysToMoveIn)}, on ${longDate(p.moveInDate)}.`
  if (stageCode === 'MOVE_IN') return p.daysToMoveIn <= 0 ? `Day ${1 - p.daysToMoveIn} in your new home.` : `You move in ${whenPhrase(p.daysToMoveIn)}.`
  if (p.daysToLeaseEnd < 0) return `Your lease ended on ${longDate(p.leaseEnd)}.`
  return `Your lease ends ${whenPhrase(p.daysToLeaseEnd)}, on ${longDate(p.leaseEnd)}.`
}

export interface SectionGroup {
  label: string
  /** The tab this group is (its icon), when it is one. */
  tabKey?: string
  /** `key` is the page's key where it is a tab page (its description is in livingCopy `PAGE_BLURBS`). */
  items: { key?: string; label: string; route: string; status: 'LIVE' | 'PREVIEW' | 'PLANNED' }[]
}

/**
 * Every page the resident may use, grouped: Home, each tab of the current phase and Me. A page's status says what it is today: LIVE, a read-only PREVIEW, or PLANNED (its page says it is not built yet). Past phases are not listed: the server sends the navigation for the current one only.
 */
export function allSections(me: Pick<LivingMeData, 'tabs'>): SectionGroup[] {
  const groups: SectionGroup[] = [{ label: 'Home', items: [{ label: 'Home', route: HOME_ROUTE, status: 'LIVE' }, { label: 'Updates', route: UPDATES_ROUTE, status: 'LIVE' }] }]
  for (const t of phaseTabs(me.tabs)) groups.push({ label: t.label, tabKey: t.key, items: t.pages.map((p) => ({ key: p.key, label: p.label, route: p.route, status: p.availability })) })
  groups.push({ label: 'Me', items: [{ label: 'Me', route: ME_ROUTE, status: 'LIVE' }, { label: 'Display settings', route: `${ME_ROUTE}/settings`, status: 'LIVE' }, { label: 'How you are told', route: `${ME_ROUTE}/notifications`, status: 'LIVE' }, { label: 'My records', route: `${ME_ROUTE}/records`, status: 'LIVE' }, { label: 'Privacy and my data', route: `${ME_ROUTE}/privacy`, status: 'LIVE' }, { label: 'Family access', route: `${ME_ROUTE}/family`, status: 'LIVE' }, { label: 'Words we use', route: `${ME_ROUTE}/words`, status: 'LIVE' }, { label: 'All sections', route: `${ME_ROUTE}/sections`, status: 'LIVE' }] })
  return groups
}
