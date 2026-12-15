import { z } from 'zod'
import type { ProspectData, ProspectLeadData } from '../../../shared/api/types'
import { phoneOk } from './leasingBrowse'

/**
 * Campus Leasing prospect pages (LSG5): framework-free. Whether an email is verified, which choices are saved, what the application system reported and whether an invitation exists are the
 * server's facts (LeasingProspectRules.cs, LeasingProspectService.cs); this only words them and gives the forms the checks the server repeats.
 */

export const codeSchema = z.object({ code: z.string().trim().regex(/^\d{6}$/, 'Enter the six digits from the message.') })
export type CodeValues = z.infer<typeof codeSchema>

export const contactSchema = z.object({
  followUp: z.enum(['EMAIL', 'PHONE', 'NONE'], { message: 'Choose how you would like us to follow up.' }),
  phone: z.string().trim(),
  consent: z.boolean().refine((v) => v, 'Tick the box to say we may use your details to reply.'),
}).superRefine((v, ctx) => {
  if (v.followUp === 'PHONE' && !phoneOk(v.phone)) ctx.addIssue({ code: 'custom', path: ['phone'], message: 'Enter a phone number we can call, or choose email.' })
  else if (v.phone !== '' && !phoneOk(v.phone)) ctx.addIssue({ code: 'custom', path: ['phone'], message: 'Enter a phone number with seven to fifteen digits, or leave it empty.' })
})
export type ContactValues = z.infer<typeof contactSchema>

/** Field messages from a 400, keyed by form field. */
export function serverProspectErrors(fieldErrors: Readonly<Record<string, readonly string[]>> | undefined): Record<string, string> {
  const out: Record<string, string> = {}
  for (const [k, v] of Object.entries(fieldErrors ?? {})) if (v[0]) out[k] = v[0]
  return out
}

export const FOLLOW_UP_WORDS: Readonly<Record<string, string>> = { EMAIL: 'Email me', PHONE: 'Call me', NONE: 'Do not contact me yet' }

/** The one sentence under the page title. */
export function verificationSummary(d: Pick<ProspectData, 'emailVerified' | 'emailMasked'>): string {
  return d.emailVerified ? `${d.emailMasked} is verified.` : `${d.emailMasked} is not verified yet. Saving choices, booking under your name and applying all need it.`
}

export function savedSummary(d: Pick<ProspectData, 'saved' | 'maxSaved'>): string {
  if (d.saved.length === 0) return 'You have not saved a place yet.'
  return `${d.saved.length} of ${d.maxSaved} places saved.`
}

/** "Fall House, 20 Nov 2026, you chose email, wording LSG-CONSENT-1". */
export function leadLine(l: Pick<ProspectLeadData, 'propertyName' | 'createdAtUtc' | 'followUp' | 'consentVersion'>): string {
  return `${l.propertyName}, ${formatDay(l.createdAtUtc.slice(0, 10))}, you chose "${FOLLOW_UP_WORDS[l.followUp] ?? l.followUp}", consent wording ${l.consentVersion}`
}

export function formatDay(iso: string): string {
  const [y, m, d] = iso.split('-').map(Number)
  if (!y || !m || !d) return iso
  return new Date(Date.UTC(y, m - 1, d)).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' })
}

/** What the simulated application system is asked to report, in words for the button. */
export const REPORT_WORDS: Readonly<Record<string, string>> = { IN_REVIEW: 'Report: in review', LEASE_SIGNED: 'Report: lease signed', WITHDRAWN: 'Report: withdrawn' }

export const handoffTone = (status: string): 'good' | 'bad' | 'neutral' => (status === 'LEASE_SIGNED' ? 'good' : status === 'WITHDRAWN' ? 'bad' : 'neutral')

/** The pages of the Apply tab that draw real data. */
export const PROSPECT_LIVE_PAGES: readonly string[] = ['leasing/apply/saved', 'leasing/apply/apply']
