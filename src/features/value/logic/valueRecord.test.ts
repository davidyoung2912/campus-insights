import { describe, expect, it } from 'vitest'
import { basisText, quarterRows } from './valueRecord'

describe('value record', () => {
  it('leaves a basis with no findings empty rather than zero', () => {
    const [row] = quarterRows([{ quarter: '2026 Q4', found: 2, acted: 1, measuredCount: 1, measuredAmount: 100, estimatedCount: 0, estimatedAmount: 0, notKnown: 1 }])
    expect([row.measured, row.estimated]).toEqual([100, null])
  })

  it('words the basis', () => {
    expect([basisText('MEASURED'), basisText('ESTIMATED'), basisText('UNKNOWN')]).toEqual(['Measured', 'Estimated', 'Not known'])
  })
})
