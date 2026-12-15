import { z } from 'zod'
import type { CrewFieldData, CrewJobData } from '../../../shared/api/types'
import type { Tone } from './crewJobs'

/**
 * Campus Crew field execution (CRW3): framework-free words and checks. Who may work a job, whether it can be handed over and why not are the server's decisions (CrewFieldRules.cs);
 * nothing here decides them. This only says them plainly and gives the line form the same checks so a mistake shows before a round trip.
 */

export type FieldState = CrewFieldData['state']

export const fieldTone = (s: FieldState): Tone => (s === 'COMPLETED' ? 'good' : s === 'ARRIVED' ? 'warn' : s === 'BLOCKED' ? 'bad' : 'neutral')

/** "3 of 5 done" for the checklist. */
export function checklistText(checklist: readonly { done: boolean }[]): string {
  const done = checklist.filter((c) => c.done).length
  return done === checklist.length ? 'All done' : `${done} of ${checklist.length} done`
}

/** "2 added, 3 not yet" for the sample pictures. */
export function evidenceText(evidence: readonly { added: boolean }[]): string {
  const added = evidence.filter((e) => e.added).length
  return added === 0 ? 'None added yet' : `${added} of ${evidence.length} added`
}

/** The button on a queue card: what the person does next with an accepted job. Null when the job is not theirs to work. */
export function workButtonLabel(j: Pick<CrewJobData, 'state' | 'canWork' | 'fieldState'>): string | null {
  if (j.state !== 'ACCEPTED' || !j.canWork) return null
  return j.fieldState === 'NOT_STARTED' ? 'Start work' : j.fieldState === 'COMPLETED' ? 'See what you sent' : 'Open work'
}

/** The checks on a line, the same as the server's. Quantity is typed text. */
export const MATERIAL_MAX = 99
export const LABOUR_MAX = 12
export const lineSchema = z.object({
  kind: z.enum(['MATERIAL', 'LABOUR'], { message: 'Choose materials or labour.' }),
  itemCode: z.string(),
  quantity: z.string().trim().min(1, 'Enter an amount.'),
}).superRefine((v, ctx) => {
  const q = Number(v.quantity)
  if (v.kind === 'MATERIAL') {
    if (!v.itemCode) ctx.addIssue({ code: 'custom', path: ['itemCode'], message: 'Choose the material.' })
    if (!Number.isInteger(q) || q < 1 || q > MATERIAL_MAX) ctx.addIssue({ code: 'custom', path: ['quantity'], message: `Enter a whole number from 1 to ${MATERIAL_MAX}.` })
  } else if (!Number.isFinite(q) || q < 0.25 || q > LABOUR_MAX || (q * 4) % 1 !== 0) {
    ctx.addIssue({ code: 'custom', path: ['quantity'], message: `Enter hours in quarter hours, from 0.25 to ${LABOUR_MAX}.` })
  }
})
export type LineValues = z.infer<typeof lineSchema>

/** The server's per-field messages (a 422), first message per field. */
export function lineServerErrors(fieldErrors: Readonly<Record<string, readonly string[]>> | undefined): Partial<Record<'kind' | 'itemCode' | 'quantity', string>> {
  const out: Partial<Record<'kind' | 'itemCode' | 'quantity', string>> = {}
  if (!fieldErrors) return out
  for (const f of ['kind', 'itemCode', 'quantity'] as const) {
    const m = fieldErrors[f]?.[0]
    if (m) out[f] = m
  }
  return out
}
