import { describe, expect, it } from 'vitest'
import { rollOutProblem, rollOutProgress } from './rollOut'

const draft = { title: 'Check valves', description: '', priority: 'HIGH', dueDate: '', propertyIds: ['a', 'b'] }

describe('roll-out', () => {
  it('needs a title and two to twenty properties', () => {
    expect(rollOutProblem(draft)).toBeNull()
    expect(rollOutProblem({ ...draft, title: ' ' })).toBe('Enter a title.')
    expect(rollOutProblem({ ...draft, propertyIds: ['a'] })).toContain('at least two')
    expect(rollOutProblem({ ...draft, propertyIds: Array.from({ length: 21 }, (_, i) => String(i)) })).toContain('at most 20')
  })
  it('says what is done and what needs attention', () => {
    expect(rollOutProgress({ total: 3, done: 1, blocked: 0, late: 2, hidden: 0 })).toBe('1 of 3 done, 2 late')
  })
})
