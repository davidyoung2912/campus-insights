import { describe, expect, it } from 'vitest'
import { hintsFor, NO_HINTS, TOP_AFTER } from './scrollHintRules'

const page = (scrollTop: number, scrollHeight = 3000, clientHeight = 800) => hintsFor({ scrollTop, clientHeight, scrollHeight })

describe('scroll hints', () => {
  it('shows nothing when the content fits', () => {
    expect(page(0, 800)).toEqual(NO_HINTS)
    expect(page(0, 805)).toEqual(NO_HINTS)
  })
  it('at the top shows only the down arrow', () => {
    expect(page(0)).toEqual({ up: false, down: true, top: false })
  })
  it('part way down shows both arrows, and Top once far enough', () => {
    expect(page(100)).toEqual({ up: true, down: true, top: false })
    expect(page(TOP_AFTER + 1)).toEqual({ up: true, down: true, top: true })
  })
  it('at the bottom shows the up arrow and Top, not the down arrow', () => {
    expect(page(2200)).toEqual({ up: true, down: false, top: true })
  })
})
