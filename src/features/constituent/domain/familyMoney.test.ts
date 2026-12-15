import { describe, expect, it } from 'vitest'
import { APPS } from './apps'
import { chargeTone, chargeWhen, formatMoney, moneySummary, MONEY_LIVE_PAGES, whyNotPayable } from './familyMoney'
import { isLivePage } from './familyTasks'

describe('money in words', () => {
  it('formats dollars', () => expect(formatMoney(1150)).toBe('$1,150.00'))
  it('says when a charge is due, late or paid', () => {
    expect(chargeWhen({ state: 'DUE', dueDate: '2027-01-05', daysLeft: 22, paidAtUtc: null })).toBe('Due 5 Jan 2027, in 22 days')
    expect(chargeWhen({ state: 'DUE_SOON', dueDate: '2026-12-15', daysLeft: 1, paidAtUtc: null })).toBe('Due 15 Dec 2026, in 1 day')
    expect(chargeWhen({ state: 'OVERDUE', dueDate: '2026-12-10', daysLeft: -4, paidAtUtc: null })).toBe('Overdue by 4 days (was due 10 Dec 2026)')
    expect(chargeWhen({ state: 'PAID', dueDate: '2026-12-05', daysLeft: null, paidAtUtc: '2026-12-04T15:20:00Z' })).toBe('Paid 4 Dec 2026')
  })
  it('gives each state a tone', () => expect((['PAID', 'OVERDUE', 'DUE_SOON', 'DUE'] as const).map(chargeTone)).toEqual(['good', 'bad', 'warn', 'neutral']))
})

describe('the summary line', () => {
  it('says what is owed and what is late', () => {
    expect(moneySummary({ balanceDue: 0, currency: 'USD', charges: [] })).toBe('There are no charges for you.')
    expect(moneySummary({ balanceDue: 0, currency: 'USD', charges: [{ state: 'PAID' }] })).toBe('Everything is paid.')
    expect(moneySummary({ balanceDue: 1370, currency: 'USD', charges: [{ state: 'DUE_SOON' }, { state: 'OVERDUE' }, { state: 'PAID' }] })).toBe('$1,370.00 still to pay across 2 charges, 1 overdue.')
  })
  it('explains why there is no Pay button', () => {
    expect(whyNotPayable({ state: 'DUE', canPay: true })).toBe('')
    expect(whyNotPayable({ state: 'PAID', canPay: false })).toContain('Nothing more')
  })
})

describe('live pages', () => {
  it('are pages of the Money tab that exist and are marked live', () => {
    const money = APPS.family.tabs.find((t) => t.key === 'money')!
    for (const id of MONEY_LIVE_PAGES) {
      const [app, tab, page] = id.split('/')
      expect(app).toBe('family'); expect(tab).toBe('money')
      expect(money.pages.some((p) => p.key === page)).toBe(true)
      expect(isLivePage(app, tab, page)).toBe(true)
    }
  })
})
