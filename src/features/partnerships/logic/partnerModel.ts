export const SEVERITIES = [{ value: 'LOW', label: 'Low' }, { value: 'MEDIUM', label: 'Medium' }, { value: 'HIGH', label: 'High' }]

export const packStatusText = (code: string): string => (code === 'APPROVED' ? 'approved' : 'draft, waiting for approval')

/** A completion line for a pack: completed of due, or a plain statement when nothing was due. */
export function packCompletion(due: number, completed: number): string {
  if (due === 0) return 'No obligation was due in the period.'
  return `${completed} of ${due} obligations completed in the period (${Math.round((completed / due) * 100)}%).`
}

export type IssueForm = { title: string; severity: string; due: string }

export function isIsoDate(text: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(text)) return false
  const d = new Date(`${text}T00:00:00Z`)
  return !Number.isNaN(d.getTime()) && d.toISOString().startsWith(text)
}

export function issueProblems(f: IssueForm, today: string): Record<string, string> {
  const e: Record<string, string> = {}
  const t = f.title.trim()
  if (t.length === 0 || t.length > 180) e.title = 'A title of 1 to 180 characters is required.'
  if (f.due && !isIsoDate(f.due)) e.due = 'Use a date as YYYY-MM-DD, or leave it empty.'
  else if (f.due && f.due < today) e.due = 'The due date cannot be in the past.'
  return e
}

/** Delivered as a percentage of committed, or a dash when nothing is committed. */
export const deliveredText = (ratio: number | null | undefined): string => (ratio == null ? '–' : `${Math.round(ratio * 100)}%`)
