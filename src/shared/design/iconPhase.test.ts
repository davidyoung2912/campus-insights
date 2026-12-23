import { describe, expect, it } from 'vitest'
import { PHASE_SPAN, phaseDelay } from './iconPhase'

describe('the icon animation phase', () => {
  it('is a negative delay, so an icon starts part way through rather than waiting', () => {
    expect(phaseDelay(0.5)).toBe('-10.00s')
    expect(phaseDelay(0.999)).toBe('-19.98s')
  })
  it('spans several times the longest icon animation', () => {
    expect(PHASE_SPAN).toBeGreaterThan(3.4 * 3)
  })
})
