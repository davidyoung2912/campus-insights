import { describe, expect, it } from 'vitest'
import { days, stepRows } from './processTime'

describe('process time', () => {
  it('says when there is no middle', () => {
    expect([days(null), days(1), days(4.5), days(0)]).toEqual(['not known', '1 day', '4.5 days', '0 days'])
  })

  it('reads step and team codes as words', () => {
    const rows = stepRows({ process: 'TURN', title: 'Unit turn', cases: 1, finishedCases: 0, steps: [{ step: 'SIGN_OFF', team: 'PROPERTY', completed: 0, waiting: 1, returns: 0 }] })
    expect(rows[0]).toMatchObject({ step: 'Sign off', team: 'Property', median: null, oldest: null })
  })
})
