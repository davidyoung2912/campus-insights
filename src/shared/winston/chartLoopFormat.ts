/** Framework-free wording for the chart-to-action loop panel. A missing ratio reads "not enough yet", never 0%. */
export function ratioText(value: number | null | undefined): string {
  return value === null || value === undefined ? 'not enough yet' : `${Math.round(value * 100)}%`
}

export function daysText(value: number | null | undefined): string {
  if (value === null || value === undefined) return 'not enough yet'
  const d = Math.round(value * 10) / 10
  return `${d} ${d === 1 ? 'day' : 'days'}`
}

const LABELS: Record<string, string> = {
  RECOVERED: 'Recovered', IMPROVING: 'Improving', NO_CHANGE: 'No change', WORSE: 'Worse', UNKNOWN: 'Could not be measured',
  HELPFUL: 'Helpful', ALREADY_KNEW: 'Already knew', NOT_RELEVANT: 'Not relevant', WRONG_STEP: 'Wrong step', TOO_VAGUE: 'Too vague', OTHER: 'Other',
}

export function loopLabel(code: string): string {
  return LABELS[code] ?? code
}
