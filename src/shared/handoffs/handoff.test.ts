import { describe, expect, it } from 'vitest'
import { handoffProblem, handoffReady } from './handoff'

describe('hand-off dialog rules', () => {
  it('needs a property, a team and ten characters', () => {
    const body = { propertyId: 'p', dutyCode: 'MAINTENANCE', text: 'Door closer' }
    expect(handoffReady(body)).toBe(true)
    expect(handoffReady({ ...body, dutyCode: '' })).toBe(false)
    expect(handoffReady({ ...body, text: '  short   ' })).toBe(false)
  })
  it('says that a refusal means nobody is named', () => expect(handoffProblem('conflict')).toContain('Nobody is named'))
})
