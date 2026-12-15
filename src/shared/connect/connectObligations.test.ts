import { describe, expect, it } from 'vitest'
import { canSeeObligations, countsText, noteProblem, referenceProblem, timingTone, titleProblem } from './connectObligations'

describe('reference code', () => {
  it('accepts a document code', () => expect(referenceProblem('DOC-RPT-2026.Q4')).toBeNull())
  it('refuses empty, short and long codes', () => {
    expect(referenceProblem('  ')).not.toBeNull()
    expect(referenceProblem('ab')).not.toBeNull()
    expect(referenceProblem('A'.repeat(41))).not.toBeNull()
  })
  it('refuses a link or a space', () => {
    expect(referenceProblem('https://x.test/a')).not.toBeNull()
    expect(referenceProblem('DOC 1')).not.toBeNull()
    expect(referenceProblem('-DOC1')).not.toBeNull()
  })
})

describe('title and note', () => {
  it('needs a title of at most 120', () => {
    expect(titleProblem('')).not.toBeNull()
    expect(titleProblem('x'.repeat(121))).not.toBeNull()
    expect(titleProblem('Quarterly report')).toBeNull()
  })
  it('allows no note, but not an address or link', () => {
    expect(noteProblem('')).toBeNull()
    expect(noteProblem('Held on site.')).toBeNull()
    expect(noteProblem('mail me at a@b.test')).not.toBeNull()
    expect(noteProblem('see https://x.test')).not.toBeNull()
    expect(noteProblem('x'.repeat(201))).not.toBeNull()
  })
})

describe('words', () => {
  it('says plainly what is outstanding', () => {
    expect(countsText({ total: 0, complete: 0, overdue: 0, dueSoon: 0, waitingForReview: 0, openRecords: 0 })).toBe('The agreement lists no obligations.')
    expect(countsText({ total: 3, complete: 1, overdue: 1, dueSoon: 0, waitingForReview: 2, openRecords: 1 })).toBe('1 of 3 complete, 1 overdue, 2 evidence waiting for review, 1 open record.')
  })
  it('tones timing', () => {
    expect(timingTone('OVERDUE')).toBe('bad')
    expect(timingTone('DUE_SOON')).toBe('watch')
    expect(timingTone('DONE')).toBe('good')
  })
  it('opens the register only when in force and permitted', () => {
    const ent = [{ productCode: 'OBLIGATIONS', productTitle: '', actionCodes: ['VIEW'], actionTitles: [] }]
    expect(canSeeObligations({ inForce: true, entitlements: ent })).toBe(true)
    expect(canSeeObligations({ inForce: false, entitlements: ent })).toBe(false)
    expect(canSeeObligations({ inForce: true, entitlements: [] })).toBe(false)
  })
})
