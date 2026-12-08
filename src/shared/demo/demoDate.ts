/** Stepping the demonstration date. Dates are calendar days in ISO text, kept inside what the synthetic data covers. */
export function stepDate(today: string, days: number, earliest: string, latest: string): string {
  const d = new Date(`${today}T00:00:00Z`)
  d.setUTCDate(d.getUTCDate() + days)
  const next = d.toISOString().slice(0, 10)
  return next < earliest ? earliest : next > latest ? latest : next
}
