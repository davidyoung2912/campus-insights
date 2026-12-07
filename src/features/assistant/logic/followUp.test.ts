import { describe, expect, it } from 'vitest'
import { previousFor, propertyNamed, subjectAfter } from './followUp'

const properties = [
  { propertyId: 'a', propertyName: 'Harborstone Commons', propertyCode: 'E-001' },
  { propertyId: 'b', propertyName: 'Canyon Row', propertyCode: 'W-002' },
  { propertyId: 'c', propertyName: 'Canyon Heights', propertyCode: 'W-003' },
]

describe('follow-ups', () => {
  it('finds a property by code, name or an unshared first word', () => {
    expect(propertyNamed('and at E-001?', properties)).toBe('a')
    expect(propertyNamed('what about Harborstone', properties)).toBe('a')
    expect(propertyNamed('and Canyon Heights?', properties)).toBe('c')
    expect(propertyNamed('and Canyon?', properties)).toBeUndefined()
    expect(propertyNamed('and the next property?', properties)).toBeUndefined()
  })
  it('keeps the standalone question and moves the property on', () => {
    const first = subjectAfter(null, 'Why is NOI off?', {})
    expect(previousFor(first, 'a')).toEqual({ question: 'Why is NOI off?', propertyId: 'a' })
    expect(subjectAfter(first, 'and at Harborstone?', { isFollowUp: true, propertyId: 'a' })).toEqual({ question: 'Why is NOI off?', propertyId: 'a' })
    expect(subjectAfter(first, 'What is leased occupancy?', { isFollowUp: false })).toEqual({ question: 'What is leased occupancy?' })
  })
})
