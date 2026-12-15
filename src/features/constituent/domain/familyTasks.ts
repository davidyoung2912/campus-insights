import { z } from 'zod'
import type { FamilyDocumentData, FamilyTaskData } from '../../../shared/api/types'

/**
 * Campus Family task centre (FAM2): framework-free words and checks. Which task is overdue, who may sign and what proof is valid are the server's decisions (FamilyTaskRules.cs);
 * nothing here decides them. This only says them plainly and gives the form the same checks so a mistake shows before a round trip.
 */

export type TaskState = FamilyTaskData['state']
export type Tone = 'good' | 'warn' | 'bad' | 'neutral'

export const TASK_STATE_LABEL: Readonly<Record<TaskState, string>> = { DONE: 'Done', OVERDUE: 'Overdue', DUE_SOON: 'Due soon', OPEN: 'To do' }

export const taskTone = (s: TaskState): Tone => (s === 'DONE' ? 'good' : s === 'OVERDUE' ? 'bad' : s === 'DUE_SOON' ? 'warn' : 'neutral')

/** "Due 28 Dec, in 14 days", "Overdue by 2 days", "Done 8 Dec". Dates are whole days, never times. */
export function deadlineText(t: Pick<FamilyTaskData, 'state' | 'dueDate' | 'daysLeft' | 'completedAtUtc'>): string {
  const due = formatDay(t.dueDate)
  if (t.state === 'DONE') return t.completedAtUtc ? `Done ${formatDay(t.completedAtUtc.slice(0, 10))}` : 'Done'
  const d = t.daysLeft ?? 0
  if (d < 0) return `Overdue by ${-d} day${d === -1 ? '' : 's'} (was due ${due})`
  if (d === 0) return `Due today (${due})`
  return `Due ${due}, in ${d} day${d === 1 ? '' : 's'}`
}

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']

/** A yyyy-mm-dd day as "28 Dec 2026", with no time zone shift. */
export function formatDay(iso: string): string {
  const [y, m, d] = iso.slice(0, 10).split('-').map(Number)
  if (!y || !m || !d) return iso
  return `${d} ${MONTHS[m - 1]} ${y}`
}

/** One sentence at the top of the task list: what is left, most urgent first. */
export function taskSummary(tasks: readonly Pick<FamilyTaskData, 'state'>[]): string {
  const open = tasks.filter((t) => t.state !== 'DONE')
  if (tasks.length === 0) return 'There is nothing for you to do.'
  if (open.length === 0) return 'Everything asked of you is done.'
  const overdue = open.filter((t) => t.state === 'OVERDUE').length
  const soon = open.filter((t) => t.state === 'DUE_SOON').length
  const parts = [`${open.length} still to do`]
  if (overdue > 0) parts.push(`${overdue} overdue`)
  if (soon > 0) parts.push(`${soon} due soon`)
  return parts.join(', ') + '.'
}

export const documentTone = (d: Pick<FamilyDocumentData, 'status'>): Tone =>
  d.status === 'SIGNED' || d.status === 'ACCEPTED' ? 'good' : d.status === 'REJECTED' ? 'bad' : d.status === 'SENT_FOR_SIGNATURE' ? 'warn' : 'neutral'

/** Why a document cannot be acted on by this person, when it cannot. Plain words, never a reason that blames the person. */
export function whyNotActionable(d: Pick<FamilyDocumentData, 'code' | 'status' | 'canSign' | 'canProvideProof'>): string {
  if (d.canSign || d.canProvideProof) return ''
  if (d.status === 'SIGNED' || d.status === 'ACCEPTED') return 'Nothing more to do here.'
  if (d.status === 'SUBMITTED') return 'Waiting for the property team to review it.'
  if (d.code === 'GUARANTY') return 'Only the person named as the signer can sign the guaranty.'
  return 'You cannot give this right now.'
}

/** The proof form. The server repeats these checks and adds the date rule from today's business date, so the date's minimum is only a hint here. */
export const MIN_COVER_DAYS = 30
export const proofSchema = z.object({
  referenceCode: z.string().trim().toUpperCase().regex(/^[A-Z0-9][A-Z0-9-]{5,29}$/, 'Enter the reference from the certificate: 6 to 30 letters, numbers or dashes.'),
  expiryDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Enter the date the cover ends.'),
})
export type ProofValues = z.infer<typeof proofSchema>

/** The server's per-field messages (a 422), first message per field. */
export function proofServerErrors(fieldErrors: Readonly<Record<string, readonly string[]>> | undefined): Partial<Record<keyof ProofValues, string>> {
  const out: Partial<Record<keyof ProofValues, string>> = {}
  if (!fieldErrors) return out
  for (const key of ['referenceCode', 'expiryDate'] as const) {
    const first = fieldErrors[key]?.[0]
    if (first) out[key] = first
  }
  return out
}

/** The pages of the Documents tab that draw real data. A page not listed still shows its plan. */
export const LIVE_PAGES: ReadonlySet<string> = new Set([
  'family/documents/tasks', 'family/documents/guaranty', 'family/documents/insurance',
  'family/money/charges', 'family/money/pay', // FAM3, see familyMoney.ts
  'family/move-in/arrival', 'family/move-in/checklist', 'family/move-in/notices', // FAM4, see familyMoveIn.ts
  'crew/jobs/queue', // CRW2, see crewJobs.ts
  'crew/turns/batches', 'crew/turns/schedule', // CRW5, see crewBatches.ts
  'leasing/home/search', 'leasing/home/property', // LSG1, see leasingBrowse.ts
  'leasing/ask/questions', 'leasing/ask/person', // LSG3, see leasingAsk.ts
  'leasing/tour/book', // LSG4, see leasingTour.ts
  'leasing/apply/saved', 'leasing/apply/apply', // LSG5, see leasingProspect.ts
])
export const isLivePage = (app: string, tab: string, page: string): boolean => LIVE_PAGES.has(`${app}/${tab}/${page}`)
