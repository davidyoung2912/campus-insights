import { z } from 'zod'
import type { ApplicationDocumentData, ApplicationTaskData } from '../../../shared/api/types'
import { formatDay, type Tone } from './familyTasks'

/**
 * The applicant workspace (LSG10): framework-free words and checks. What is complete, what may be sent and what the status is are the server's decisions (LeasingApplicationRules.cs);
 * nothing here decides them.
 */

export const APPLICATION_SLUGS = {
  continuity: 'application-continuity-and-secure-launch',
  identity: 'applicant-identity-verification',
  checklist: 'personalized-application-checklist',
  documents: 'secure-document-submission-and-tracking',
  timeline: 'application-status-timeline',
  corrections: 'missing-information-and-correction-loop',
  messages: 'decision-and-communication-center',
  terms: 'plain-language-terms-and-fee-explanation',
  invitation: 'co-applicant-and-guarantor-invitation',
  signature: 'electronic-signature-handoff',
  fees: 'payment-and-fee-task-handoff',
  transition: 'lease-confirmed-resident-transition',
} as const

/** The pages a co-applicant or guarantor has; the server's catalogue lists the same ones. */
export const PARTY_SLUGS = ['identity', 'checklist', 'documents', 'timeline', 'corrections', 'invitation', 'signature', 'terms'] as const

export const signatureTone = (status: string): Tone => (status === 'SIGNED' ? 'good' : status === 'DECLINED' ? 'bad' : 'neutral')

export const FEE_STATE_LABEL: Readonly<Record<string, string>> = { DUE: 'To pay', PAID: 'Paid', NOT_YET: 'Not due yet' }

export const money = (amount: number, currency: string): string => new Intl.NumberFormat('en-US', { style: 'currency', currency }).format(amount)

export const inviteSchema = z.object({ kind: z.string().min(1, 'Choose who you are inviting.'), email: z.email('Enter a valid email address.') })
export type InviteValues = z.infer<typeof inviteSchema>

export const acceptPartySchema = z.object({
  displayName: z.string().trim().min(1, 'Enter the name you want shown.').max(80, 'Use at most 80 characters.'),
  password: z.string().min(12, 'Use at least 12 characters.').max(200, 'Use at most 200 characters.'),
  confirmPassword: z.string(),
  confirmed: z.boolean().refine((v) => v, 'Confirm that you have reviewed what you will and will not see.'),
}).refine((v) => v.password === v.confirmPassword, { path: ['confirmPassword'], message: 'The two passwords must match.' })
export type AcceptPartyValues = z.infer<typeof acceptPartySchema>

export const TASK_LABEL: Readonly<Record<string, string>> = { COMPLETED: 'Done', PENDING: 'To do', BLOCKED: 'Blocked', WAIVED: 'Not needed' }
export const taskStatusTone = (status: string): Tone => (status === 'COMPLETED' ? 'good' : status === 'PENDING' ? 'warn' : 'neutral')

export const identityTone = (state: string): Tone => (state === 'VERIFIED' ? 'good' : state === 'FAILED' ? 'bad' : state === 'NOT_STARTED' ? 'neutral' : 'warn')

export const stageTone = (stage: string): Tone =>
  stage === 'APPROVED' || stage === 'LEASE_EXECUTED' ? 'good' : stage === 'DECLINED' || stage === 'WITHDRAWN' ? 'bad' : stage === 'ACTION_REQUIRED' ? 'warn' : 'neutral'

export const documentStatusTone = (status: string): Tone => (status === 'ACCEPTED' ? 'good' : status === 'REPLACE_REQUESTED' ? 'bad' : 'neutral')

export const OWNER_WORDS: Readonly<Record<string, string>> = { APPLICANT: 'You', GUARANTOR: 'Your guarantor', PROPERTY: 'The property', PROVIDER: 'Another service' }

export const dueText = (t: Pick<ApplicationTaskData, 'status' | 'dueDate'>): string => (t.dueDate && t.status === 'PENDING' ? `Due ${formatDay(t.dueDate)}` : '')

/** "2 done, 3 to do, 4 blocked": what is left, without implying that every step applies to everyone. */
export function checklistSummary(tasks: readonly Pick<ApplicationTaskData, 'status'>[]): string {
  if (tasks.length === 0) return 'There is nothing on your checklist.'
  const count = (s: string) => tasks.filter((t) => t.status === s).length
  return (['COMPLETED', 'PENDING', 'BLOCKED', 'WAIVED'] as const)
    .filter((s) => count(s) > 0).map((s) => `${count(s)} ${TASK_LABEL[s]!.toLowerCase()}`).join(', ') + '.'
}

/** The documents whose latest version was asked for again. Versions come newest first. */
export const needsCorrection = (documents: readonly ApplicationDocumentData[]): ApplicationDocumentData[] => documents.filter((d) => d.versions[0]?.status === 'REPLACE_REQUESTED')

export const detailsSchema = z.object({
  applicantType: z.string().min(1, 'Choose what best describes you.'),
  term: z.string().min(1, 'Choose when you want to move in.'),
  roomPreference: z.string().min(1, 'Choose a room preference.'),
  leaseMonths: z.string().min(1, 'Choose a lease length.'),
  firstTimeRenter: z.boolean(),
})
export type DetailsValues = z.infer<typeof detailsSchema>

export const NOTE_LIMIT = 300
