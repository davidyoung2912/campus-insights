import { canReachTab, pagesFor, tabRoute, tabsFor, type AppDef, type PageDef, type ProfileDef, type TabDef } from './apps'
import { EXTENSION_IDS } from '../../../shared/product/product'
import { isLivePage } from './familyTasks'
import { LIVING_HOUSEHOLD_APP, LIVING_TEAM_APP } from './livingPersonas'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'

/**
 * The pictures of the shared frame (docs/visual-pages-plan.md, VP12): Home, All sections, Welcome and the placeholder pages. The flows are the pages' own words with no
 * figures; a Home picture is a tab page's own picture, pointing at that page. Framework-free.
 */

const PROPOSED: ReadonlySet<string> = new Set(EXTENSION_IDS)
const PARTY_PROFILES: ReadonlySet<string> = new Set(['co_applicant', 'guarantor'])

/** Whether a page draws real data for this relationship, or is still a plan. ConstituentTabPage and All sections both ask here. */
export function isWorkingPage(app: AppDef, profile: ProfileDef, tab: TabDef, page: PageDef): boolean {
  if (app.base === LIVING_HOUSEHOLD_APP.base) return true
  if (app.base === LIVING_TEAM_APP.base) return /^LV0[345]-/.test(page.source)
  return !app.base && isLivePage(app.id, tab.key, page.key) && (tab.key !== 'application' || profile.code === 'applicant' || PARTY_PROFILES.has(profile.code))
}

/** The address of the first page this relationship may open that matches, or null: a persona who may not reach a tab gets no picture of it. */
export function reachableRoute(app: AppDef, profile: ProfileDef, matches: (p: PageDef) => boolean): string | null {
  for (const tab of tabsFor(app, profile)) {
    if (!canReachTab(profile, tab.key)) continue
    const page = pagesFor(profile, tab).find(matches)
    if (page) return tabRoute(app, tab, page.key)
  }
  return null
}

export const routeOfPage = (app: AppDef, profile: ProfileDef, key: string) => reachableRoute(app, profile, (p) => p.key === key)
export const routeOfFeature = (app: AppDef, profile: ProfileDef, source: string) => reachableRoute(app, profile, (p) => p.source === source)

/** A tab page's picture drawn on Home: its rows are on that page, so every mark points there. */
export const onHome = (data: PictureData, href: string): PictureData => ({ ...data, marks: data.marks.map((m): Mark => ({ ...m, row: undefined, href })) })

const flow = (title: string, marks: readonly Mark[]): PictureData => ({ kind: 'flow', title, marks })
const words = (list: readonly string[]): Mark[] => list.map((label, i) => ({ id: String(i), label }))

/** A placeholder page's own "What you can do", as steps. A page with fewer than three starts from its own purpose sentence. */
export const planFlow = (page: PageDef): PictureData => flow('Preview: what this page will offer', words(page.willDo.length < 3 ? [page.intro, ...page.willDo] : page.willDo))

export const firstStepsFlow = (profile: ProfileDef): PictureData => flow('Your first steps, in order', words(profile.welcome.firstSteps))

/** A proposed app's Home: its tabs as one path. */
export const tabPathFlow = (app: AppDef, profile: ProfileDef): PictureData =>
  flow('The parts of this app', tabsFor(app, profile).filter((t) => t.key !== 'home' && t.key !== 'me').map((t) => ({ id: t.key, label: t.label, href: tabRoute(app, t), detail: [t.blurb] })))

/** One tile for each page this relationship may open, by tab: working or preview. One mark per page, so nothing is counted. */
export function sectionTiles(app: AppDef, profile: ProfileDef): PictureData {
  return {
    kind: 'tiles', title: 'Working and preview pages in each tab',
    marks: tabsFor(app, profile).flatMap((tab) => pagesFor(profile, tab).map((p): Mark => {
      const working = isWorkingPage(app, profile, tab, p) || (tab.key === 'home' && tab.pages[0]?.key === p.key && !PROPOSED.has(app.id)) || (tab.key === 'me' && !PROPOSED.has(app.id))
      return { id: `${tab.key}-${p.key}`, label: p.label, group: tab.label, state: working ? 'done' : 'later', stateText: working ? 'Working' : 'Preview', href: tabRoute(app, tab, p.key) }
    })),
  }
}
