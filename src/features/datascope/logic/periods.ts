/**
 * The quick periods: they fill From and To once, counted back from the as-of date, and do not roll forward afterwards. A month-grain dataset is read in
 * whole months, ending with the last complete one, as the server reads it.
 */
export interface QuickPeriod { id: string; label: string; from: string; to: string }

const iso = (year: number, month: number, day: number) => new Date(Date.UTC(year, month, day)).toISOString().slice(0, 10)

export function quickPeriods(monthGrain: boolean, asOf: string): QuickPeriod[] {
  const [y, m, d] = asOf.split('-').map(Number) as [number, number, number]
  const month = m - 1
  if (!monthGrain) {
    const last = (id: string, label: string, from: string): QuickPeriod => ({ id, label, from, to: asOf })
    return [
      last('30d', 'Last 30 days', iso(y, month, d - 29)),
      last('90d', 'Last 90 days', iso(y, month, d - 89)),
      // A year back to the day after, keeping to the end of a shorter month (29 February).
      last('12m', 'Last 12 months', iso(y - 1, month, Math.min(d, new Date(Date.UTC(y - 1, m, 0)).getUTCDate()) + 1)),
      last('year', 'This year', iso(y, 0, 1)),
    ]
  }
  // Day 0 of a month is the last day of the month before. The as-of month counts only on its final day.
  const end = new Date(Date.UTC(y, iso(y, month, d + 1).endsWith('-01') ? m : month, 0))
  const ey = end.getUTCFullYear()
  const em = end.getUTCMonth()
  const to = end.toISOString().slice(0, 10)
  const months = (id: string, label: string, count: number): QuickPeriod => ({ id, label, from: iso(ey, em - count + 1, 1), to })
  return [
    months('3m', 'Last 3 months', 3),
    months('6m', 'Last 6 months', 6),
    months('12m', 'Last 12 months', 12),
    // Before January is complete, this year has no month to show.
    ...(ey === y ? [months('year', 'This year', em + 1)] : []),
  ]
}
