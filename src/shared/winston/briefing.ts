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

/** The server's sentence starts with the severity ("High: …"), which the badge beside it already says. */
export function itemText(item: Pick<BriefingItemData, 'severity' | 'text'>): string {
  const prefix = `${severityLabel(item.severity)}: `
  return item.text.startsWith(prefix) ? item.text.slice(prefix.length) : item.text
}

/** Starting value, untuned: how many items Home shows before "Show all", so the figures stay near the top. */
export const HOME_BRIEFING_ITEMS = 3

/** The sentence a screen reader hears when the briefing loads: how many items need the person, or that none do. */
export const summaryLine = (shownCount: number): string => (shownCount === 0 ? 'Nothing needs you right now.' : shownCount === 1 ? 'One thing needs you.' : `${shownCount} things need you.`)

/** An in-app route only: one slash, then path characters and an optional query. Anything else is shown as text and never linked. */
export const safeBriefingRoute = (route: string | undefined): string | null => (route && /^\/(?!\/)[\w\-/]*(\?[\w=&-]*)?$/.test(route) ? route : null)

/** The daily digest (X4): the first time the briefing loads on a device each day it is summarised once, in the page. The date shown last is kept on the device only. */
export const DIGEST_KEY = 'winston.briefing.digest'

const ISO_DAY = /^\d{4}-\d{2}-\d{2}$/
export const parseDigestDay = (raw: string | null): string | null => (raw && ISO_DAY.test(raw) ? raw : null)

/** Show the digest when it has not been shown today and there is something to say. A quiet day needs no digest. */
export const shouldShowDigest = (lastShown: string | null, today: string, shownCount: number): boolean => shownCount > 0 && lastShown !== today

/** One sentence: how many things need the person and the most severe one, by its own text. */
export function digestLine(shown: readonly BriefingItemData[]): string {
  if (shown.length === 0) return summaryLine(0)
  const rank = (s: BriefingItemData['severity']): number => (s === 'CRITICAL' ? 0 : s === 'HIGH' ? 1 : 2)
  const first = [...shown].sort((a, b) => rank(a.severity) - rank(b.severity))[0]!
  return `Today’s digest: ${summaryLine(shown.length)} Most urgent: ${itemText(first)}`
}
