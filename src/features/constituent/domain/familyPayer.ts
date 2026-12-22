/** The authorized payer's pages (FAM10): which page draws what, and plain words. Framework-free. Every payment state and date rule is the server's (FamilyPayerRules.cs). */

export type PayerView = 'authority' | 'payments' | 'recovery' | 'autopay' | 'reminders' | 'answers' | 'help'

const VIEWS: Readonly<Record<string, PayerView>> = {
  authority: 'authority',
  payments: 'payments',
  recovery: 'recovery',
  autopay: 'autopay',
  reminders: 'reminders',
  'billing-answers': 'answers',
  'payment-help': 'help',
}

export const PAYER_LIVE_PAGES: readonly string[] = Object.keys(VIEWS).map((k) => `family/money/${k}`)

export const payerViewOf = (page: string): PayerView | undefined => VIEWS[page]

export const paymentTone = (status: string) => (status === 'APPLIED' || status === 'SUCCEEDED' ? 'good' : status === 'DECLINED' || status === 'REVERSED' ? 'bad' : 'warn')

/** The payments that did not go through, for the recovery page. */
export const failedPayments = <T extends { status: string }>(payments: readonly T[]): T[] => payments.filter((p) => p.status === 'DECLINED' || p.status === 'REVERSED')

export const needsTransaction = (topicCode: string) => topicCode === 'DISPUTE' || topicCode === 'REFUND'

/** Why the autopay form cannot be sent yet, in plain words; empty when it can. The server checks again. */
export function autopayProblem(limit: string, endDate: string, maxLimit: number): string {
  const n = Number(limit)
  if (!limit.trim() || !Number.isFinite(n) || n <= 0 || n > maxLimit) return `Enter an amount up to $${maxLimit.toLocaleString('en-US')}.`
  if (!endDate) return 'Choose the last day.'
  return ''
}
