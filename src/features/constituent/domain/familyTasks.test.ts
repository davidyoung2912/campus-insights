import { describe, expect, it } from 'vitest'
import { APPS } from './apps'
import { deadlineText, formatDay, isLivePage, LIVE_PAGES, proofSchema, taskSummary, taskTone, whyNotActionable } from './familyTasks'

describe('deadlines in words', () => {
  it('says when a task is due, late or done', () => {
    expect(deadlineText({ state: 'OPEN', dueDate: '2026-12-28', daysLeft: 14, completedAtUtc: null })).toBe('Due 28 Dec 2026, in 14 days')
    expect(deadlineText({ state: 'DUE_SOON', dueDate: '2026-12-15', daysLeft: 1, completedAtUtc: null })).toBe('Due 15 Dec 2026, in 1 day')
    expect(deadlineText({ state: 'DUE_SOON', dueDate: '2026-12-14', daysLeft: 0, completedAtUtc: null })).toBe('Due today (14 Dec 2026)')
    expect(deadlineText({ state: 'OVERDUE', dueDate: '2026-12-12', daysLeft: -2, completedAtUtc: null })).toBe('Overdue by 2 days (was due 12 Dec 2026)')
    expect(deadlineText({ state: 'DONE', dueDate: '2026-12-10', daysLeft: null, completedAtUtc: '2026-12-08T09:00:00Z' })).toBe('Done 8 Dec 2026')
  })
  it('formats a day without a time zone shift', () => expect(formatDay('2027-01-05')).toBe('5 Jan 2027'))
  it('gives each state a tone', () => {
    expect([taskTone('DONE'), taskTone('OVERDUE'), taskTone('DUE_SOON'), taskTone('OPEN')]).toEqual(['good', 'bad', 'warn', 'neutral'])
  })
})

describe('the summary line', () => {
  it('counts what is left, then what is late or soon', () => {
    expect(taskSummary([])).toBe('There is nothing for you to do.')
    expect(taskSummary([{ state: 'DONE' }])).toBe('Everything asked of you is done.')
    expect(taskSummary([{ state: 'OVERDUE' }, { state: 'DUE_SOON' }, { state: 'OPEN' }, { state: 'DONE' }])).toBe('3 still to do, 1 overdue, 1 due soon.')
  })
})

describe('why a document cannot be acted on', () => {
  it('is silent when the person can act, and plain otherwise', () => {
    expect(whyNotActionable({ code: 'GUARANTY', status: 'SENT_FOR_SIGNATURE', canSign: true, canProvideProof: false })).toBe('')
    expect(whyNotActionable({ code: 'GUARANTY', status: 'SENT_FOR_SIGNATURE', canSign: false, canProvideProof: false })).toContain('named as the signer')
    expect(whyNotActionable({ code: 'INSURANCE_PROOF', status: 'SUBMITTED', canSign: false, canProvideProof: false })).toContain('review')
    expect(whyNotActionable({ code: 'GUARANTY', status: 'SIGNED', canSign: false, canProvideProof: false })).toContain('Nothing more')
  })
})

describe('the proof form', () => {
  it('uppercases and checks the reference and needs a date', () => {
    const ok = proofSchema.safeParse({ referenceCode: ' pol-12345 ', expiryDate: '2027-06-30' })
    expect(ok.success && ok.data.referenceCode).toBe('POL-12345')
    expect(proofSchema.safeParse({ referenceCode: 'ab', expiryDate: '2027-06-30' }).success).toBe(false)
    expect(proofSchema.safeParse({ referenceCode: 'POL-12345', expiryDate: '' }).success).toBe(false)
  })
})

describe('live pages', () => {
  it('are pages that exist in the Documents tab of Campus Family', () => {
    const docs = APPS.family.tabs.find((t) => t.key === 'documents')!
    for (const key of [...LIVE_PAGES].filter((k) => k.startsWith('family/documents/'))) {
      const [app, tab, page] = key.split('/')
      expect(app).toBe('family'); expect(tab).toBe('documents')
      expect(docs.pages.some((p) => p.key === page), key).toBe(true)
      expect(isLivePage(app!, tab!, page!)).toBe(true)
    }
    expect(isLivePage('family', 'home', 'home')).toBe(false)
  })
})
