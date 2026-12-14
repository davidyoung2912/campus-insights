/** How a visitor moves through the About site: tab keys, the next page to read and the demo tour's tracks. Framework-free. */
import { SITE_PAGES, type SitePage } from './content'

export function tabAfter(at: number, key: string, count: number): number | null {
  if (key === 'ArrowRight') return (at + 1) % count
  if (key === 'ArrowLeft') return (at - 1 + count) % count
  if (key === 'Home') return 0
  if (key === 'End') return count - 1
  return null
}

/** The page to read next: the menu's order, with the technical pages ending back at the demo. The demo itself is the end. */
export function nextPage(path: string, pages: readonly SitePage[] = SITE_PAGES, endPath = 'demo'): SitePage | null {
  if (path === endPath) return null
  const i = pages.findIndex((p) => p.path === path)
  if (i < 0) return null
  const next = pages[i + 1]
  return next ?? pages.find((p) => p.path === endPath) ?? null
}

export const TRACKS = ['Leasing', 'Finance', 'Operations', 'Partners and risk'] as const
export type Track = (typeof TRACKS)[number]

/** Which track each of the further tour stops belongs to, by the account it signs in as. */
export const TRACK_OF: Readonly<Record<string, Track>> = {
  'demo.leasing': 'Leasing', 'demo.marketing': 'Leasing',
  'demo.cfo': 'Finance', 'demo.procurement': 'Finance',
  'demo.facilities': 'Operations', 'demo.pm.e001': 'Operations', 'demo.coo': 'Operations', 'demo.development': 'Operations',
  'demo.partner': 'Partners and risk', 'demo.legal': 'Partners and risk',
}
