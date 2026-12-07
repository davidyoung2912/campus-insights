import { describe, expect, it } from 'vitest'
import { anchorFor } from './tourAnchors'

describe('tour anchors', () => {
  it('points at the part of the page a step names, and at nothing otherwise', () => {
    expect(anchorFor('Start with the ranking to see who is ahead.')).toBe('.ranking')
    expect(anchorFor('The NOI bridge reconciles to the total.')).toBe('.chart')
    expect(anchorFor('Each card names its period.')).toBe('.kpi')
    expect(anchorFor('Comments are kept with the action.')).toBeNull()
  })
})
