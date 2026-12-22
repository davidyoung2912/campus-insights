/** Words and small rules for the Ahead screen, framework-free. Readiness is decided by the server; nothing is calculated here. */
export const WINDOWS = [14, 30, 90] as const

export const READINESS: Readonly<Record<string, { label: string; badge: string }>> = {
  AT_RISK: { label: 'At risk', badge: 'badge--bad' },
  NO_OWNER: { label: 'No owner', badge: 'badge--warn' },
  NO_ACTIVITY: { label: 'No activity', badge: 'badge--warn' },
  ON_TRACK: { label: 'On track', badge: 'badge--good' },
}

export const RESPONSES: Readonly<Record<string, string>> = { USEFUL: 'Useful', NOT_RELEVANT: 'Not relevant', CASE: 'Case opened' }

export const needsAttention = <T extends { readiness: string }>(items: readonly T[]) => items.filter((i) => i.readiness !== 'ON_TRACK')

export interface LoadTable {
  weeks: string[]
  rows: { duty: string; label: string; counts: (number | null)[] }[]
}

/** One row a duty, one column a week. A week with nothing is null, shown as a dash. */
export function loadTable(load: readonly { dutyCode: string; dutyLabel: string; weekStart: string; count: number }[]): LoadTable {
  const weeks = [...new Set(load.map((l) => l.weekStart))].sort()
  const duties = [...new Map(load.map((l) => [l.dutyCode, l.dutyLabel]))].sort((a, b) => a[1].localeCompare(b[1]))
  return {
    weeks,
    rows: duties.map(([duty, label]) => ({ duty, label, counts: weeks.map((w) => load.find((l) => l.dutyCode === duty && l.weekStart === w)?.count ?? null) })),
  }
}
