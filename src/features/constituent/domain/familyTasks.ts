import { formatDay } from './day'
import { GUARANTY_LIVE_PAGES } from './familyGuaranty'
import { PAYER_LIVE_PAGES } from './familyPayer'
import { SHARING_LIVE_PAGES } from './familySharing'
import { DELEGATE_LIVE_PAGES } from './familyDelegate'
import { SUPPORTER_LIVE_PAGES } from './familySupporter'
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

export { formatDay }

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
  'leasing/home/pricing', 'leasing/home/compare', // LSG9, see leasingShortlist.ts
  'leasing/ask/questions', 'leasing/ask/person', // LSG3, see leasingAsk.ts
  'leasing/tour/book', // LSG4, see leasingTour.ts
  'leasing/apply/saved', 'leasing/apply/apply', // LSG5, see leasingProspect.ts
  // LSG10, see leasingApplication.ts
  'leasing/application/application-continuity-and-secure-launch', 'leasing/application/applicant-identity-verification', 'leasing/application/personalized-application-checklist',
  'leasing/application/secure-document-submission-and-tracking', 'leasing/application/application-status-timeline', 'leasing/application/missing-information-and-correction-loop',
  'leasing/application/decision-and-communication-center', 'leasing/application/plain-language-terms-and-fee-explanation',
  // LSG12, see leasingSupport.ts
  'leasing/apply/share',
  'leasing/shared/family-friendly-tour-mode', 'leasing/shared/shared-property-shortlist', 'leasing/shared/coordinated-tour-party-and-logistics',
  'leasing/shared/tour-notes-and-prospect-controlled-sharing', 'leasing/shared/prospect-privacy-and-share-controls',
  'leasing/costs/housing-cost-and-fee-guide', 'leasing/costs/family-leasing-faq', 'leasing/costs/guarantor-process-preview', 'leasing/costs/move-in-travel-and-logistics-guide',
  'leasing/costs/leasing-team-contact-and-callback-request', 'leasing/costs/family-notification-preferences', 'leasing/costs/verified-handoff-to-campus-family',
  // LSG14, see leasingTourDay.ts
  'leasing/today/daily-tour-roster-and-capacity-board', 'leasing/today/visitor-check-in-and-identity-match', 'leasing/today/property-specific-tour-route', 'leasing/today/tour-talking-points-and-verified-feature-notes',
  'leasing/access/self-guided-tour-credential-console', 'leasing/access/tour-access-and-entry-event-monitor', 'leasing/access/model-unit-and-property-readiness-check',
  'leasing/outcomes/tour-outcome-capture', 'leasing/outcomes/no-show-and-reschedule-workflow', 'leasing/outcomes/tour-exception-and-safety-escalation',
  'leasing/closeout/tour-day-communications', 'leasing/closeout/tour-operations-closeout', 'leasing/tour/self',
  // LSG15, see leasingManager.ts
  'leasing/funnel/leasing-funnel-command-center', 'leasing/funnel/inventory-coverage-and-demand-fit', 'leasing/funnel/stage-conversion-and-leakage-analysis',
  'leasing/team/response-time-and-service-level-monitor', 'leasing/team/leasing-staffing-and-tour-capacity-planner', 'leasing/team/cancellation-and-application-fallout-review',
  'leasing/offers/concession-and-offer-policy-guardrails', 'leasing/offers/marketing-source-and-campaign-outcome-view', 'leasing/offers/property-and-peer-cohort-benchmarking',
  'leasing/recovery/mycroft-leasing-exception-review', 'leasing/recovery/recovery-plan-and-outcome-tracking', 'leasing/recovery/hudson-leasing-review-brief',
  // LSG16, see leasingMarketing.ts
  'leasing/content/property-content-publishing-workflow', 'leasing/content/campaign-landing-page-builder', 'leasing/content/property-listing-quality-monitor',
  'leasing/campaigns/campaign-and-lead-source-registry', 'leasing/campaigns/creative-and-message-experiment-manager', 'leasing/campaigns/campaign-calendar-and-cross-property-coordination',
  'leasing/campaigns/referral-and-university-channel-toolkit', 'leasing/spend/demand-spend-and-pacing-view', 'leasing/spend/marketing-attribution-and-executive-pack',
  'leasing/audience/qualified-lead-quality-scorecard', 'leasing/audience/reputation-and-feedback-theme-monitor', 'leasing/audience/audience-and-message-preference-rules',
  // LSG13, see leasingDesk.ts
  'leasing/leads/unified-assigned-lead-inbox', 'leasing/leads/lead-de-duplication-and-ownership', 'leasing/leads/contact-preference-and-context-card',
  'leasing/followup/next-best-follow-up-queue', 'leasing/followup/omnichannel-interaction-timeline', 'leasing/followup/prospect-specific-next-step-plan', 'leasing/followup/human-escalation-from-leasing-concierge',
  'leasing/desk/availability-and-pricing-share-cards', 'leasing/desk/tour-scheduling-workbench', 'leasing/desk/application-handoff-visibility',
  'leasing/quality/source-system-activity-capture', 'leasing/quality/consultant-coaching-and-quality-view',
  ...GUARANTY_LIVE_PAGES, // FAM9, see familyGuaranty.ts
  ...PAYER_LIVE_PAGES, // FAM10, see familyPayer.ts
  ...SHARING_LIVE_PAGES, // FAM6, see familySharing.ts
  ...SUPPORTER_LIVE_PAGES, // FAM7, see familySupporter.ts
  ...DELEGATE_LIVE_PAGES, // FAM8, see familyDelegate.ts
  // LSG11
  'leasing/application/co-applicant-and-guarantor-invitation', 'leasing/application/electronic-signature-handoff',
  'leasing/application/payment-and-fee-task-handoff', 'leasing/application/lease-confirmed-resident-transition',
])
export const isLivePage = (app: string, tab: string, page: string): boolean => LIVE_PAGES.has(`${app}/${tab}/${page}`)
