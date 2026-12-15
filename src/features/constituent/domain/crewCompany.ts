import type { CrewCompanyData, VendorDocumentData, VendorWorkerData } from '../../../shared/api/types'

/**
 * Campus Crew company page (CRW1): framework-free words. Which company or worker is suspended or expired, and what blocks new work, are the server's decisions (VendorRules.cs);
 * nothing here decides them. This only chooses a tone and says the result plainly.
 */

export type Tone = 'good' | 'warn' | 'bad' | 'neutral'

export const stateTone = (s: CrewCompanyData['companyState'] | VendorWorkerData['state']): Tone => (s === 'ACTIVE' ? 'good' : s === 'SUSPENDED' ? 'bad' : 'warn')

export const documentTone = (s: VendorDocumentData['state']): Tone => (s === 'VALID' ? 'good' : s === 'ENDING_SOON' ? 'warn' : 'bad')

/** One sentence at the top of the page: whether new work can be offered, and why not. */
export function offerSummary(c: Pick<CrewCompanyData, 'canBeAssigned' | 'blockReason'>): string {
  return c.canBeAssigned ? 'New work can be offered to you.' : (c.blockReason ?? 'New work cannot be offered to you right now.')
}

/** "3 of 4 approved" for the properties the company covers; an ended approval is not counted. */
export function coverageSummary(coverage: readonly { approved: boolean }[]): string {
  if (coverage.length === 0) return 'No properties are approved yet.'
  return `${coverage.filter((c) => c.approved).length} of ${coverage.length} approved`
}

/** How many roster members can be offered new work. */
export function rosterSummary(workers: readonly Pick<VendorWorkerData, 'canBeAssigned'>[]): string {
  const ok = workers.filter((w) => w.canBeAssigned).length
  return `${ok} of ${workers.length} can be offered new work`
}
