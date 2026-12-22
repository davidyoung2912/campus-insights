import { describe, expect, it } from 'vitest'
import { autopayProblem, failedPayments, needsTransaction, PAYER_LIVE_PAGES, payerViewOf, paymentTone } from './familyPayer'
import { isLivePage } from './familyTasks'

describe('authorized payer pages', () => {
  it('draws every FAM10 page as live', () => {
    expect(PAYER_LIVE_PAGES).toHaveLength(7)
    for (const path of PAYER_LIVE_PAGES) {
      const [app, tab, page] = path.split('/') as [string, string, string]
      expect(isLivePage(app, tab, page), path).toBe(true)
      expect(payerViewOf(page), path).toBeDefined()
    }
  })

  it('keeps only declined and reversed payments for recovery', () => {
    expect(failedPayments([{ status: 'APPLIED' }, { status: 'DECLINED' }, { status: 'REVERSED' }, { status: 'PENDING' }])).toHaveLength(2)
    expect(paymentTone('PENDING')).toBe('warn')
  })

  it('asks for a transaction on a dispute or refund', () => {
    expect(needsTransaction('DISPUTE')).toBe(true)
    expect(needsTransaction('PAYMENT')).toBe(false)
  })

  it('says why autopay cannot be set', () => {
    expect(autopayProblem('', '2027-01-01', 10000)).toMatch(/amount/)
    expect(autopayProblem('20000', '2027-01-01', 10000)).toMatch(/amount/)
    expect(autopayProblem('100', '', 10000)).toMatch(/last day/)
    expect(autopayProblem('100', '2027-01-01', 10000)).toBe('')
  })
})
