export const gateStatusText = (code: string): string =>
  ({ NOT_REQUESTED: 'not requested', PENDING: 'waiting for a decision', APPROVED: 'approved', REJECTED: 'rejected' } as Record<string, string>)[code] ?? code.toLowerCase()

/** A signed percentage with one decimal ("+12.5%"), or a dash when there is no value. */
export function signedPercent(ratio: number | null | undefined): string {
  if (ratio == null) return '–'
  const p = Math.round(ratio * 1000) / 10
  return `${p > 0 ? '+' : ''}${p}%`
}

/** Days late (positive) or early (negative) in words; a dash when unknown. */
export function slipText(days: number | null | undefined): string {
  if (days == null) return '–'
  if (days === 0) return 'on baseline'
  return `${Math.abs(days)} day${Math.abs(days) === 1 ? '' : 's'} ${days > 0 ? 'late' : 'early'}`
}

export type EvidenceForm = { title: string; reference: string }

export function evidenceProblems(f: EvidenceForm): Record<string, string> {
  const e: Record<string, string> = {}
  if (!f.title.trim() || f.title.trim().length > 160) e.title = 'A title of 1 to 160 characters is required.'
  const r = f.reference.trim()
  if (!r || r.length > 80) e.reference = 'A reference code of 1 to 80 characters is required.'
  else if (r.includes('://') || r.includes('\\') || (r.includes(' ') && r.includes('/'))) e.reference = 'Give a document reference code, not a link or a file path.'
  return e
}
