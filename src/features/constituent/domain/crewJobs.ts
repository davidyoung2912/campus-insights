import { z } from 'zod'
import type { CrewJobData, CrewJobsData } from '../../../shared/api/types'

/**
 * Campus Crew work queue (CRW2): framework-free words and checks. Which jobs a person sees, who may accept, decline, assign or ask, and why not, are the server's decisions
 * (CrewJobRules.cs); nothing here decides them. This only says them plainly and gives the question form the same checks so a mistake shows before a round trip.
 */

export type JobState = CrewJobData['state']
export type Tone = 'good' | 'warn' | 'bad' | 'neutral'

export const jobTone = (s: JobState): Tone => (s === 'ACCEPTED' ? 'good' : s === 'OFFERED' ? 'warn' : s === 'DECLINED' ? 'neutral' : 'bad')

/** "Offer open until 18 Dec", "Offer ended 10 Dec", "Accepted", "Declined". Whole days, never times. */
export function offerText(j: Pick<CrewJobData, 'state' | 'offeredUntil' | 'declineReason'>, formatDay: (iso: string) => string): string {
  if (j.state === 'OFFERED') return `Answer by ${formatDay(j.offeredUntil)}`
  if (j.state === 'EXPIRED') return `Offer ended ${formatDay(j.offeredUntil)}`
  if (j.state === 'DECLINED') return j.declineReason ? `Declined: ${j.declineReason.toLowerCase()}` : 'Declined'
  return 'Accepted'
}

/** One sentence at the top of the queue: what is waiting, what is accepted. */
export function queueSummary(d: Pick<CrewJobsData, 'roleCode' | 'waitingCount' | 'acceptedCount' | 'endedCount' | 'jobs'>): string {
  if (d.roleCode === 'INVOICE_SUBMITTER') return 'Your role does not work the queue.'
  if (d.jobs.length === 0) return d.roleCode === 'TECHNICIAN' ? 'No jobs are assigned to you.' : 'No jobs have been offered to your company.'
  const parts = [`${d.waitingCount} waiting for an answer`, `${d.acceptedCount} accepted`]
  if (d.endedCount > 0) parts.push(`${d.endedCount} ended`)
  return parts.join(', ') + '.'
}

/** Waiting jobs first, then accepted, then the rest; within each, the earlier window first. The server already orders by window, so this is a stable sort on state only. */
export function orderJobs(jobs: readonly CrewJobData[]): CrewJobData[] {
  const rank: Record<JobState, number> = { OFFERED: 0, ACCEPTED: 1, EXPIRED: 2, DECLINED: 3 }
  return jobs.map((j, i) => ({ j, i })).sort((a, b) => rank[a.j.state] - rank[b.j.state] || a.i - b.i).map((x) => x.j)
}

/** The place, as the job states it: property and unit code, never a resident. */
export const placeText = (j: Pick<CrewJobData, 'propertyName' | 'unitCode'>): string => (j.unitCode ? `${j.propertyName}, unit ${j.unitCode}` : j.propertyName)

/** Who has the job, in one phrase. */
export function assigneeText(j: Pick<CrewJobData, 'assignedTo' | 'assignedToYou'>): string {
  if (j.assignedToYou) return 'Assigned to you'
  return j.assignedTo ? `Assigned to ${j.assignedTo}` : 'Not assigned yet'
}

/** True when the text has an @ sign or seven or more digits in a run (spaces, dashes, dots and brackets between digits do not break it). The server repeats this. */
export function holdsContact(text: string): boolean {
  if (text.includes('@')) return true
  let run = 0
  for (const ch of text) {
    if (ch >= '0' && ch <= '9') { run += 1; if (run >= 7) return true }
    else if (!' -.()+'.includes(ch)) run = 0
  }
  return false
}

export const MAX_NOTE = 200
export const questionSchema = z.object({
  topic: z.string().min(1, 'Choose what your question is about.'),
  note: z.string().trim().max(MAX_NOTE, `Keep the note to ${MAX_NOTE} characters or fewer.`),
}).superRefine((v, ctx) => {
  if (v.topic === 'OTHER' && v.note.length === 0) ctx.addIssue({ code: 'custom', path: ['note'], message: 'Say what you need to know.' })
  if (holdsContact(v.note)) ctx.addIssue({ code: 'custom', path: ['note'], message: 'Leave out email addresses and phone numbers. The property team can answer here.' })
})
export type QuestionValues = z.infer<typeof questionSchema>

/** The server's per-field messages (a 422), first message per field. */
export function questionServerErrors(fieldErrors: Readonly<Record<string, readonly string[]>> | undefined): Partial<Record<'topic' | 'note', string>> {
  const out: Partial<Record<'topic' | 'note', string>> = {}
  if (!fieldErrors) return out
  const t = fieldErrors.question?.[0] ?? fieldErrors.topic?.[0]
  if (t) out.topic = t
  const n = fieldErrors.note?.[0]
  if (n) out.note = n
  return out
}
