import type { FamilyChargeData, FamilyChargesData } from '../../../shared/api/types'
import { formatDay } from './familyTasks'

/**
 * Campus Family money (FAM3): framework-free words. Which charge is overdue and who may pay it are the server's decisions (FamilyMoneyRules.cs); nothing here decides them.
 * Amounts are shown, never calculated: the balance comes from the server. There is no card or bank field anywhere in the app.
 */

export type ChargeState = FamilyChargeData['state']
export type Tone = 'good' | 'warn' | 'bad' | 'neutral'

export const CHARGE_STATE_LABEL: Readonly<Record<ChargeState, string>> = { PAID: 'Paid', OVERDUE: 'Overdue', DUE_SOON: 'Due soon', DUE: 'Due' }

export const chargeTone = (s: ChargeState): Tone => (s === 'PAID' ? 'good' : s === 'OVERDUE' ? 'bad' : s === 'DUE_SOON' ? 'warn' : 'neutral')

/** "$1,150.00". The currency code is the server's; only dollars exist in the demonstration. */
export function formatMoney(amount: number, currency = 'USD'): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency }).format(amount)
}

/** "Due 20 Dec 2026, in 6 days", "Overdue by 4 days (was due 10 Dec 2026)", "Paid 4 Dec 2026". */
export function chargeWhen(c: Pick<FamilyChargeData, 'state' | 'dueDate' | 'daysLeft' | 'paidAtUtc'>): string {
  const due = formatDay(c.dueDate)
  if (c.state === 'PAID') return c.paidAtUtc ? `Paid ${formatDay(c.paidAtUtc.slice(0, 10))}` : 'Paid'
  const d = c.daysLeft ?? 0
  if (d < 0) return `Overdue by ${-d} day${d === -1 ? '' : 's'} (was due ${due})`
  if (d === 0) return `Due today (${due})`
  return `Due ${due}, in ${d} day${d === 1 ? '' : 's'}`
}

/** One sentence above the list: what is owed, and how much of it is late. */
export function moneySummary(d: Pick<FamilyChargesData, 'balanceDue' | 'currency'> & { charges: readonly Pick<FamilyChargeData, 'state'>[] }): string {
  if (d.charges.length === 0) return 'There are no charges for you.'
  const open = d.charges.filter((c) => c.state !== 'PAID')
  if (open.length === 0) return 'Everything is paid.'
  const overdue = open.filter((c) => c.state === 'OVERDUE').length
  const parts = [`${formatMoney(d.balanceDue, d.currency)} still to pay across ${open.length} charge${open.length === 1 ? '' : 's'}`]
  if (overdue > 0) parts.push(`${overdue} overdue`)
  return parts.join(', ') + '.'
}

/** Why a charge has no Pay button, in plain words; silent when it can be paid. */
export function whyNotPayable(c: Pick<FamilyChargeData, 'state' | 'canPay'>): string {
  if (c.canPay) return ''
  return c.state === 'PAID' ? 'Nothing more to pay.' : 'You cannot pay this charge.'
}

/** The pages of the Money tab that draw real data. */
export const MONEY_LIVE_PAGES: readonly string[] = ['family/money/charges', 'family/money/pay']
