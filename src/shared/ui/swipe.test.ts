import { describe, expect, it } from 'vitest'
import { SWIPE_DISTANCE, isSwipe } from './swipe'

describe('swipe', () => {
  it('needs distance and a sideways movement to the right', () => {
    expect(isSwipe(SWIPE_DISTANCE, 0)).toBe(true)
    expect(isSwipe(SWIPE_DISTANCE - 1, 0)).toBe(false)
    expect(isSwipe(-200, 0)).toBe(false)
    expect(isSwipe(120, 90)).toBe(false)
  })
})
