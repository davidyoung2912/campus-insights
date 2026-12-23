import { matchPath } from 'react-router'

/** Route patterns that have tips, most specific first. The pattern is also the tip id. */
export const TIP_ROUTES: readonly string[] = [
  '/',
  '/performance',
  '/performance/properties/:propertyId/structure',
  '/performance/properties/:propertyId',
  '/records/:kind/:recordId',
  '/finance',
  '/finance/properties/:propertyId',
  '/finance/why',
  '/planners',
  '/process',
  '/value',
  '/season',
  '/predictions',
  '/work/automations',
  '/facilities',
  '/procurement',
  '/marketing',
  '/asset',
  '/development',
  '/partnerships',
  '/investor',
  '/legal',
  '/pricing',
  '/collections',
  '/resident-comms',
  '/turns',
  '/maintenance',
  '/crew-review',
  '/work',
  '/work/approvals',
  '/work/actions/:actionId',
  '/work/exceptions/:exceptionId',
  '/work/cases/:caseId',
  '/work/places',
  '/work/places/:kind/:placeKey',
  '/work/places/threads/:threadId',
  '/work/announcements',
  '/work/announcements/:announcementId',
  '/work/incidents',
  '/work/incidents/:incidentId',
  '/work/notices',
  '/work/day',
  '/work/field',
  '/work/ahead',
  '/work/cycles',
  '/work/cycles/:cycleId',
  '/work/commentary',
  '/work/shared-outside',
  '/work/handovers',
  '/work/answers',
  '/work/roll-outs',
  '/work/roll-outs/:rollOutId',
  '/work/decision-requests',
  '/work/decision-requests/:requestId',
  '/reviews',
  '/reviews/:reviewCode',
  '/analysis',
  '/datascope',
  '/datascope/a/:analysisId',
  '/kpi/:metricCode',
  '/search',
  '/alerts',
  '/me',
  '/me/settings',
  '/me/reports',
  '/me/snapshots',
  '/me/winston',
  '/me/data-health',
  '/mycroft',
  '/mycroft/events',
  '/mycroft/findings',
  '/findings/:findingId',
  '/mycroft/activity',
  '/mycroft/simulator',
  '/mycroft/configuration',
  '/mycroft/delivery',
  '/mycroft/rules/:ruleCode',
  '/mycroft/findings/:findingId',
  '/winston',
  '/me/meetings',
  '/me/access',
  '/me/governance',
  '/me/glossary',
  '/me/team',
  '/me/responsibilities',
  '/me/notices',
  '/me/slack',
  '/me/slack/channels',
  '/me/slack/shared',
  '/me/decisions',
  '/me/collections',
  '/me/following',
  '/me/weekly',
  '/me/exports',
  '/me/report-builder',
  '/me/packs',
  '/me/compare',
]

/** The tip id for a path (the route pattern it matches), or null when the page has no tips. */
export function tipIdForPath(pathname: string): string | null {
  return TIP_ROUTES.find((p) => matchPath({ path: p, end: true }, pathname)) ?? null
}

export type TipProgress = Readonly<Record<string, number>>

/** The tip to show now: the next one after those dismissed, or null when none are left. */
export function nextTip(tips: readonly string[] | undefined, progress: TipProgress, id: string): { n: number; total: number; text: string } | null {
  if (!tips) return null
  const n = (progress[id] ?? 0) + 1
  const text = tips[n - 1]
  return text ? { n, total: tips.length, text } : null
}

/** Progress after Got It! on a page: one more tip dismissed, never past the page's last. */
export function dismissIn(progress: TipProgress, id: string, total: number): TipProgress {
  return { ...progress, [id]: Math.min(total, (progress[id] ?? 0) + 1) }
}

/** Reads stored progress; anything that is not a count is dropped. */
export function parseProgress(raw: string | null | undefined): TipProgress {
  try {
    const parsed: unknown = raw ? JSON.parse(raw) : {}
    if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) return {}
    return Object.fromEntries(Object.entries(parsed).filter((e): e is [string, number] => Number.isInteger(e[1]) && (e[1] as number) > 0))
  } catch { return {} }
}
