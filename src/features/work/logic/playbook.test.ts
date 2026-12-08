import { describe, expect, it } from 'vitest'
import { playbookCode, playbookProblem, playbookRequests, type PlaybookDraft } from './playbook'

const draft: PlaybookDraft = { title: ' Check filters ', description: '', priority: 'MEDIUM', dueDate: '', propertyIds: ['a', 'b'] }

describe('playbook', () => {
  it('makes one request a property under one initiative code', () => {
    const code = playbookCode('2026-12-07', 'ab-12cd34')
    expect(code).toBe('PB-20261207-AB12CD')
    expect(playbookRequests(draft, code).map((r) => [r.propertyId, r.initiativeCode, r.title])).toEqual([['a', code, 'Check filters'], ['b', code, 'Check filters']])
  })
  it('needs a title and two properties', () => {
    expect(playbookProblem(draft)).toBeNull()
    expect(playbookProblem({ ...draft, propertyIds: ['a'] })).toMatch(/two/)
    expect(playbookProblem({ ...draft, title: ' ' })).toMatch(/title/)
  })
})
