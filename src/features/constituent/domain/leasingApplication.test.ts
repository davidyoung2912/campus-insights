import { describe, expect, it } from 'vitest'
import { findProfile, findTab, APPS } from './apps'
import { acceptPartySchema, APPLICATION_SLUGS, checklistSummary, detailsSchema, dueText, inviteSchema, money, needsCorrection, PARTY_SLUGS } from './leasingApplication'
import { isLivePage } from './familyTasks'

describe('the applicant workspace words', () => {
  it('names a real page of the Application tab for every working slug, and marks each working', () => {
    const pages = findTab(APPS.leasing, 'application')!.pages.map((p) => p.key)
    for (const slug of Object.values(APPLICATION_SLUGS)) {
      expect(pages, slug).toContain(slug)
      expect(isLivePage('leasing', 'application', slug), slug).toBe(true)
    }
  })
  it('counts the checklist by status', () => {
    expect(checklistSummary([])).toBe('There is nothing on your checklist.')
    expect(checklistSummary([{ status: 'COMPLETED' }, { status: 'PENDING' }, { status: 'PENDING' }, { status: 'WAIVED' }])).toBe('1 done, 2 to do, 1 not needed.')
  })
  it('shows a due date only for work still to do', () => {
    expect(dueText({ status: 'PENDING', dueDate: '2026-12-28' })).toBe('Due 28 Dec 2026')
    expect(dueText({ status: 'COMPLETED', dueDate: '2026-12-28' })).toBe('')
  })
  it('lists a document for correction only when its newest version was asked for again', () => {
    const doc = (code: string, statuses: string[]) => ({ requirementCode: code, title: code, canSubmit: false, versions: statuses.map((status) => ({ status }) as never) })
    expect(needsCorrection([doc('A', ['SUBMITTED', 'REPLACE_REQUESTED']), doc('B', ['REPLACE_REQUESTED']), doc('C', [])]).map((d) => d.requirementCode)).toEqual(['B'])
  })
  it('gives a co-applicant and a guarantor exactly the party pages, all working', () => {
    for (const code of ['co_applicant', 'guarantor']) {
      const pages = findProfile(APPS.leasing, code)!.pageAccess!.application!
      expect([...pages].sort()).toEqual(PARTY_SLUGS.map((k) => APPLICATION_SLUGS[k]).sort())
      for (const slug of pages) expect(isLivePage('leasing', 'application', slug), slug).toBe(true)
    }
  })
  it('writes money and checks an invitation and an acceptance', () => {
    expect(money(35, 'USD')).toBe('$35.00')
    expect(inviteSchema.safeParse({ kind: 'GUARANTOR', email: 'not-an-address' }).success).toBe(false)
    expect(acceptPartySchema.safeParse({ displayName: 'Robin', password: 'a-long-enough-phrase', confirmPassword: 'different-phrase-here', confirmed: true }).success).toBe(false)
  })
  it('asks for every detail', () => {
    expect(detailsSchema.safeParse({ applicantType: '', term: 'FALL_2027', roomPreference: 'PRIVATE', leaseMonths: '12', firstTimeRenter: false }).success).toBe(false)
  })
})
