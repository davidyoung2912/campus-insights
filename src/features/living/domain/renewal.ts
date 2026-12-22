import type { LivingRenewalData } from '../../../shared/api/types'
import { money } from './daily'

/**
 * Framework-free words for the renewal pages (Campus Living CL11). The server works out every rent, date and status; these only turn them into sentences.
 */

export const RENEWAL_STATUS_LABELS: Readonly<Record<string, string>> = { NONE: 'No offer yet', OPEN: 'Waiting for your answer', DECIDED: 'Answered', CLOSED: 'Closed' }
export const RENEWAL_STATUS_TONES: Readonly<Record<string, 'good' | 'watch' | 'neutral'>> = { NONE: 'neutral', OPEN: 'watch', DECIDED: 'good', CLOSED: 'neutral' }

const days = (n: number) => (n === 1 ? '1 day' : `${n} days`)

/** How long is left to answer. */
export function closingLine(status: string, closesOn: string, daysLeft: number): string {
  if (status === 'CLOSED') return `This offer closed on ${closesOn}.`
  if (daysLeft === 0) return `This offer closes today, ${closesOn}.`
  return `This offer closes on ${closesOn}, in ${days(daysLeft)}.`
}

/** The lower early rate, while it lasts; afterwards the standard rate. */
export function earlyLine(o: { earlyBy: string; earlyDaysLeft: number; earlyRent: number; standardRent: number }, today: string): string {
  if (today > o.earlyBy) return `The early rate ended on ${o.earlyBy}. Staying is now ${money(o.standardRent)} a month.`
  const left = o.earlyDaysLeft === 0 ? 'today is the last day' : `${days(o.earlyDaysLeft)} left`
  return `Answer by ${o.earlyBy} (${left}) to stay at ${money(o.earlyRent)} a month. After that it is ${money(o.standardRent)}.`
}

/** The difference from what the resident pays now, in words. */
export function rentChange(rent: number | null | undefined, current: number): string {
  if (rent == null) return 'No new rent'
  const d = rent - current
  if (d === 0) return `${money(rent)} a month, the same as now`
  return `${money(rent)} a month, ${money(Math.abs(d))} ${d > 0 ? 'more' : 'less'} than now`
}

/** What was answered, for the card that confirms it. */
export function decisionLine(d: NonNullable<LivingRenewalData['decision']>): string {
  const rent = d.monthlyRent == null ? '' : ` at ${money(d.monthlyRent)} a month`
  return `You answered "${d.answerLabel}"${rent} on ${d.decidedOn}.`
}

/** How many of the household have answered. */
export function groupLine(answered: number, total: number): string {
  if (total <= 1) return answered === 1 ? 'You have answered.' : 'You have not answered yet.'
  return `${answered} of ${total} in your household have answered.`
}
