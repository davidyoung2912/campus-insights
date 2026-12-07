import { describe, expect, it } from 'vitest'
import { definitionQuestion, rowQuestion } from './askQuestions'

describe('ask Winston questions', () => {
  it('asks for a definition only with a registry code', () => {
    expect(definitionQuestion('Leased occupancy', 'OCC-004')).toBe('What does Leased occupancy (OCC-004) mean?')
    expect(definitionQuestion('Something', 'not-a-code')).toBeNull()
  })
  it('picks a row question by where the row leads', () => {
    expect(rowQuestion('/finance/properties/x')).toBe('Why is NOI off?')
    expect(rowQuestion('/performance/properties/x')).toMatch(/leased occupancy/)
    expect(rowQuestion('/work')).toBeNull()
  })
})
