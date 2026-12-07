import type { BriefingItemData } from '../api/types'

/**
 * Winston's briefing on the client (Winston everywhere, X4). The items come from the server's rules; this module only decides what to show. A dismissal is remembered on the device
 * by the item's code, which changes when the situation does (a different count, another exception), so a dismissed item comes back when it is no longer the same thing.
 */
export const DISMISSED_KEY = 'winston.briefing.dismissed'
export const MAX_REMEMBERED = 50

export function parseDismissed(raw: string | null): string[] {
  if (!raw) return []
  try {
    const v: unknown = JSON.parse(raw)
    return Array.isArray(v) ? v.filter((x): x is string => typeof x === 'string' && x.length > 0 && x.length < 120).slice(0, MAX_REMEMBERED) : []
  } catch { return [] }
}

/** The codes worth keeping: only those still in the briefing, so the list cannot grow without limit. */
export function pruneDismissed(dismissed: readonly string[], items: readonly BriefingItemData[]): string[] {
  const live = new Set(items.map((i) => i.code))
  return dismissed.filter((c) => live.has(c)).slice(0, MAX_REMEMBERED)
}

export const split = (items: readonly BriefingItemData[], dismissed: readonly string[]) => ({
  shown: items.filter((i) => !dismissed.includes(i.code)),
  hidden: items.filter((i) => dismissed.includes(i.code)),
})

const SEVERITY_LABEL: Record<BriefingItemData['severity'], string> = { CRITICAL: 'Critical', HIGH: 'High', MEDIUM: 'Soon' }
export const severityLabel = (s: BriefingItemData['severity']): string => SEVERITY_LABEL[s]
export const severityTone = (s: BriefingItemData['severity']): 'bad' | 'watch' | 'info' => (s === 'CRITICAL' ? 'bad' : s === 'HIGH' ? 'watch' : 'info')

/** The sentence a screen reader hears when the briefing loads: how many items need the person, or that none do. */
export const summaryLine = (shownCount: number): string => (shownCount === 0 ? 'Nothing needs you right now.' : shownCount === 1 ? 'One thing needs you.' : `${shownCount} things need you.`)

/** An in-app route only: one slash, then path characters and an optional query. Anything else is shown as text and never linked. */
export const safeBriefingRoute = (route: string | undefined): string | null => (route && /^\/(?!\/)[\w\-/]*(\?[\w=&-]*)?$/.test(route) ? route : null)
