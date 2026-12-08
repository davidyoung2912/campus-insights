/**
 * How a figure stands against its yardstick, and the order a scorecard lists them. The server decides the standing and writes the sentence; this only words the badge and sorts. Framework-free.
 */
import type { KpiCardData, KpiYardstick } from '../../api/types'

const BADGES: Readonly<Record<string, { label: string; tone: 'good' | 'watch' | 'bad' }>> = {
  ON_TRACK: { label: 'On track', tone: 'good' },
  WATCH: { label: 'Watch', tone: 'watch' },
  BEHIND: { label: 'Behind', tone: 'bad' },
}

/** Null when there is nothing to judge against: no badge, only the sentence. */
export const yardstickBadge = (y: KpiYardstick | undefined) => (y ? BADGES[y.statusCode] ?? null : null)

const RANK: Readonly<Record<string, number>> = { BEHIND: 0, WATCH: 1, ON_TRACK: 2 }

/** Worst first; figures with nothing to be judged against come last, each group in the order the dashboard sent. */
export const worstFirst = (cards: readonly KpiCardData[]): KpiCardData[] => {
  const rank = (c: KpiCardData) => RANK[c.metric.yardstick?.statusCode ?? ''] ?? 3
  return cards.map((c, i) => [c, i] as const).sort(([a, i], [b, j]) => rank(a) - rank(b) || i - j).map(([c]) => c)
}

/** "2 behind, 1 to watch, 3 on track": the scorecard's one-line answer. */
export function standingSummary(cards: readonly KpiCardData[]): string {
  const count = (status: string) => cards.filter((c) => c.metric.yardstick?.statusCode === status).length
  const parts = [[count('BEHIND'), 'behind'], [count('WATCH'), 'to watch'], [count('ON_TRACK'), 'on track']] as const
  const text = parts.filter(([n]) => n > 0).map(([n, word]) => `${n} ${word}`)
  const none = cards.length - parts.reduce((sum, [n]) => sum + n, 0)
  if (none > 0) text.push(`${none} with no target`)
  return text.join(', ')
}

/** The role that owns a measure, in words. */
export const ownerName = (code: string | undefined): string | null => (code ? code.charAt(0) + code.slice(1).toLowerCase().replaceAll('_', ' ') : null)

export const kpiRoute = (metricCode: string): string => `/kpi/${encodeURIComponent(metricCode)}`
