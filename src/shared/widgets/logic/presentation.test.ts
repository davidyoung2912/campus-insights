import { describe, expect, it } from 'vitest'
import { mayAutoAdvance, slidePosition, stepSlide } from './presentation'

describe('presentation', () => {
  it('wraps in both directions', () => {
    expect(stepSlide(2, 3, 1)).toBe(0)
    expect(stepSlide(0, 3, -1)).toBe(2)
    expect(stepSlide(0, 0, 1)).toBe(0)
  })
  it('advances itself only when not paused, motion is allowed and there is more than one slide', () => {
    expect(mayAutoAdvance(false, false, 3)).toBe(true)
    expect(mayAutoAdvance(true, false, 3)).toBe(false)
    expect(mayAutoAdvance(false, true, 3)).toBe(false)
    expect(mayAutoAdvance(false, false, 1)).toBe(false)
  })
  it('reads the position', () => { expect(slidePosition(0, 4)).toBe('1 of 4') })
})
