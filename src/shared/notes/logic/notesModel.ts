export const MAX_NOTE = 1000

/** Metric codes look like OCC-005. */
export const isMetricCode = (text: string): boolean => /^[A-Za-z]{2,4}-\d{3}$/.test(text.trim())

/** A month typed as YYYY-MM, as the first day of that month for the API; null when it is not a real month. */
export function monthStart(text: string): string | null {
  const m = /^(\d{4})-(\d{2})$/.exec(text.trim())
  if (!m) return null
  const month = Number(m[2])
  return month >= 1 && month <= 12 ? `${m[1]}-${m[2]}-01` : null
}

export type NoteForm = { body: string; metric: string; month: string }

/** Field problems for a note on a property; the metric and month are optional extras. */
export function noteProblems(f: NoteForm): Record<string, string> {
  const e: Record<string, string> = {}
  const body = f.body.trim()
  if (!body) e.body = 'Write the note.'
  else if (body.length > MAX_NOTE) e.body = `Keep the note to ${MAX_NOTE} characters.`
  if (f.metric.trim() && !isMetricCode(f.metric)) e.metric = 'Use a metric code such as OCC-005, or leave it blank.'
  if (f.month.trim() && monthStart(f.month) === null) e.month = 'Use a month as YYYY-MM, or leave it blank.'
  return e
}
