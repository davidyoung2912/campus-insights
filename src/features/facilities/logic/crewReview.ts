import { z } from 'zod'
import type { CrewReviewItemData } from '../../../shared/api/types'

/**
 * Campus Crew completion review (CRW4): framework-free words and checks. Whether a job can be decided, the reasons and the rework limit are the server's (CrewReviewRules.cs); nothing here decides
 * them. This only says them plainly and gives the decision form the same checks so a mistake shows before a round trip.
 */

export type ReviewTone = 'good' | 'warn' | 'bad' | 'neutral'

export const DECISIONS = [
  { value: 'ACCEPTED', label: 'Accept' },
  { value: 'REWORK', label: 'Send back for rework' },
  { value: 'REJECTED', label: 'Reject' },
] as const
export type Decision = (typeof DECISIONS)[number]['value']

export const decisionLabel = (code: string | null | undefined): string => (code === 'ACCEPTED' ? 'Accepted' : code === 'REWORK' ? 'Sent back for rework' : code === 'REJECTED' ? 'Rejected' : 'Not reviewed')

export const decisionTone = (code: string | null | undefined): ReviewTone => (code === 'ACCEPTED' ? 'good' : code === 'REWORK' ? 'warn' : code === 'REJECTED' ? 'bad' : 'neutral')

/** "Waiting 4 days" or "Handed over today". */
export function waitingText(days: number): string {
  if (days <= 0) return 'Handed over today'
  return days === 1 ? 'Waiting 1 day' : `Waiting ${days} days`
}

/** "3 of 5 checklist items" for what the vendor ticked. */
export const checklistSummary = (done: number, total: number): string => (done === total ? 'All checklist items done' : `${done} of ${total} checklist items done`)

/** "1.5 hours" or "No labour recorded". */
export function hoursText(hours: number): string {
  if (hours <= 0) return 'No labour recorded'
  return hours === 1 ? '1 hour' : `${Number(hours.toFixed(2))} hours`
}

const PICTURES: Record<string, string> = {
  BEFORE_WIDE: 'Before, wide view', BEFORE_CLOSE: 'Before, close up', AFTER_WIDE: 'After, wide view', AFTER_CLOSE: 'After, close up', PART_LABEL: 'Part label',
}
export const pictureTitle = (code: string): string => PICTURES[code] ?? code

/** "Before, wide view; After, close up" or "No pictures". */
export const picturesText = (codes: readonly string[]): string => (codes.length === 0 ? 'No pictures' : codes.map(pictureTitle).join('; '))

/** The reasons that apply to a decision (none for an acceptance). */
export function reasonsFor(decision: string, rework: readonly { code: string; title: string }[], reject: readonly { code: string; title: string }[]) {
  return decision === 'REWORK' ? rework : decision === 'REJECTED' ? reject : []
}

/** The decision form's checks, the same as the server's: a reason is needed to send back or reject and never to accept. */
export const decisionSchema = z.object({
  decision: z.enum(['ACCEPTED', 'REWORK', 'REJECTED'], { message: 'Choose accept, rework or reject.' }),
  reasonCode: z.string(),
}).superRefine((v, ctx) => {
  if (v.decision !== 'ACCEPTED' && !v.reasonCode) ctx.addIssue({ code: 'custom', path: ['reasonCode'], message: 'Choose the reason.' })
})
export type DecisionValues = z.infer<typeof decisionSchema>

/** The server's per-field messages (a 400 or 422), first message per field. */
export function decisionServerErrors(fieldErrors: Readonly<Record<string, readonly string[]>> | undefined): Partial<Record<'decision' | 'reasonCode', string>> {
  const out: Partial<Record<'decision' | 'reasonCode', string>> = {}
  if (!fieldErrors) return out
  for (const f of ['decision', 'reasonCode'] as const) {
    const m = fieldErrors[f]?.[0]
    if (m) out[f] = m
  }
  return out
}

/** One line for the queue: the place the work was done, as codes. */
export const placeText = (j: Pick<CrewReviewItemData, 'propertyName' | 'unitCode'>): string => (j.unitCode ? `${j.propertyName}, unit ${j.unitCode}` : j.propertyName)

/** What the page says in its summary line. */
export function queueSummary(awaiting: number, late: number, withVendor: number): string {
  if (awaiting === 0 && withVendor === 0) return 'Nothing is waiting for your review.'
  const parts: string[] = []
  if (awaiting > 0) parts.push(`${awaiting} waiting for review${late > 0 ? ` (${late} late)` : ''}`)
  if (withVendor > 0) parts.push(`${withVendor} sent back to the vendor`)
  return parts.join(' · ')
}
