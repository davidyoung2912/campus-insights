import type { NavigationItem } from '../../shared/api/types'

/** The colour area a tab owns. `blue` is the default and sets no `data-area`; the others match the `[data-area]` rules in base.css. */
export type Area = 'blue' | 'teal' | 'pink' | 'gold' | 'plum'
export type TabIcon = 'home' | 'chart' | 'tasks' | 'explore' | 'user' | 'finance' | 'facilities' | 'marketing' | 'procurement' | 'development' | 'partnerships' | 'investor' | 'legal' | 'mycroft' | 'winston' | 'circle'

export interface Tab {
  key: string
  label: string
  route: string
  area: Area
  icon: TabIcon
}

/** Area and icon for each tab key the server's navigation can name (see `NavigationRules` in the API). Anything else falls back to blue. */
const KNOWN: Readonly<Record<string, { area: Area; icon: TabIcon }>> = {
  home: { area: 'blue', icon: 'home' },
  performance: { area: 'teal', icon: 'chart' },
  work: { area: 'pink', icon: 'tasks' },
  analysis: { area: 'gold', icon: 'explore' },
  finance: { area: 'gold', icon: 'finance' },
  asset: { area: 'gold', icon: 'finance' },
  facilities: { area: 'teal', icon: 'facilities' },
  marketing: { area: 'gold', icon: 'marketing' },
  procurement: { area: 'gold', icon: 'procurement' },
  development: { area: 'teal', icon: 'development' },
  partnerships: { area: 'gold', icon: 'partnerships' },
  investor: { area: 'gold', icon: 'investor' },
  legal: { area: 'plum', icon: 'legal' },
  mycroft: { area: 'plum', icon: 'mycroft' },
  winston: { area: 'plum', icon: 'winston' },
  me: { area: 'plum', icon: 'user' },
}

/** The tabs a workspace shows, in the server's order. A tab the persona does not have does not exist for them; the client never adds one. */
export function tabsFromNavigation(items: readonly NavigationItem[]): Tab[] {
  return items
    .filter((i) => i.route.startsWith('/') && !i.route.startsWith('//'))
    .map((i) => ({ key: i.key, label: i.label, route: i.route, ...(KNOWN[i.key] ?? { area: 'blue' as const, icon: 'circle' as const }) }))
}

/** What the shell shows before the workspace has loaded, or when it cannot be reached. Only the two tabs every persona has. */
export const FALLBACK_TABS: readonly Tab[] = tabsFromNavigation([
  { key: 'home', label: 'Home', route: '/' },
  { key: 'me', label: 'Me', route: '/me' },
])

const inside = (pathname: string, route: string): boolean => (route === '/' ? pathname === '/' : pathname === route || pathname.startsWith(`${route}/`))

/** The tab a path belongs to: the one with the longest matching route (the Home tab matches `/` only). */
export function tabFor(pathname: string, tabs: readonly Tab[]): Tab | undefined {
  return tabs.filter((t) => inside(pathname, t.route)).sort((a, b) => b.route.length - a.route.length)[0]
}

/** The value for `data-area` on the shell, or undefined for the default blue. */
export const areaAttribute = (tab: Tab | undefined): Exclude<Area, 'blue'> | undefined => (tab && tab.area !== 'blue' ? tab.area : undefined)

/** A tab landing page has no Back button; every screen under it does. */
export const isLanding = (pathname: string, tabs: readonly Tab[]): boolean => tabs.some((t) => t.route === pathname)

export const APP_NAME = 'Campus Insights'

/** The browser tab title for a screen; `app` is the product's name (Campus Insights unless a Campus Living screen says otherwise). */
export const pageTitle = (screen: string | undefined, app: string = APP_NAME): string => (screen ? `${screen} · ${app}` : app)
