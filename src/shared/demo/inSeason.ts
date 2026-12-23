/** Whether something made at a time was made while a season was held. */
export function madeInSeason(at: string, periods: readonly { startedAtUtc: string; resetAtUtc?: string | null }[]): boolean {
  const utc = (s: string) => Date.parse(/(Z|[+-]\d\d:\d\d)$/.test(s) ? s : `${s}Z`)
  const t = utc(at)
  return periods.some((p) => t >= utc(p.startedAtUtc) && (!p.resetAtUtc || t <= utc(p.resetAtUtc)))
}
