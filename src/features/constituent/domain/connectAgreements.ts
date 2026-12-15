import type { ConnectAgreementData, ConnectCountData } from '../../../shared/api/types'
import type { Tone } from './crewCompany'

/**
 * Campus Connect agreements page (CON1): framework-free words. Whether an agreement's access is in force, and what it permits, are the server's decisions (ConnectRules.cs);
 * nothing here decides them. This only chooses a tone and says the result plainly.
 */

export const agreementTone = (state: ConnectAgreementData['state']): Tone =>
  state === 'ACTIVE' ? 'good' : state === 'REVIEW_DUE' ? 'warn' : 'bad'

/** One line about an agreement's access: what it permits, or why nothing is shown. */
export function accessSummary(a: Pick<ConnectAgreementData, 'inForce' | 'reason' | 'entitlements'>): string {
  if (!a.inForce) return a.reason ?? 'Nothing from this agreement is shown right now.'
  const n = a.entitlements.length
  return n === 0 ? 'Access is in force, but no data product is permitted for your role.' : `${n} data ${n === 1 ? 'product is' : 'products are'} permitted for your role.`
}

/** "View, comment" for the actions on one data product. */
export function actionsText(titles: readonly string[]): string {
  const [first, ...rest] = titles
  return first ? [first, ...rest.map((t) => t.toLowerCase())].join(', ') : 'No actions'
}

/** One sentence for the review date: overdue, due soon or on its way. */
export function reviewSummary(a: Pick<ConnectAgreementData, 'state' | 'nextReviewDate'>, formatDay: (d: string) => string): string {
  if (a.state === 'REVIEW_OVERDUE') return `The access review was due ${formatDay(a.nextReviewDate)}.`
  if (a.state === 'REVIEW_DUE') return `The access review is due ${formatDay(a.nextReviewDate)}.`
  return `Next access review ${formatDay(a.nextReviewDate)}.`
}

/** Whether an agreement lets the person open the property summary (the server decides again when it is asked). */
export const canSeeSummary = (a: Pick<ConnectAgreementData, 'inForce' | 'entitlements'>): boolean =>
  a.inForce && a.entitlements.some((e) => e.productCode === 'PROPERTY_SUMMARY' && e.actionCodes.includes('VIEW'))

/** A count, or the plain words for one the server hid because the group is small. */
export const countText = (c: Pick<ConnectCountData, 'value' | 'suppressed'>, floor: number): string =>
  c.suppressed || c.value === null ? `Fewer than ${floor}, or hidden` : c.value.toLocaleString('en-US')

/** Leased occupancy as a whole percent, or the same hidden words. */
export const occupancyText = (ratio: number | null, floor: number): string => (ratio === null ? `Hidden: a group of fewer than ${floor} could be identified` : `${Math.round(ratio * 100)}%`)
