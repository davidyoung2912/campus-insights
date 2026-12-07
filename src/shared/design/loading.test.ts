import { describe, expect, it } from 'vitest'
import { holdRemaining, MIN_LOADING_MS, MIN_PAGE_LOADING_MS } from './loading'

describe('minimum loading time', () => {
  it('is half a second for the splash and shorter inside a page', () => {
    expect(MIN_LOADING_MS).toBe(500)
    expect(MIN_PAGE_LOADING_MS).toBeLessThan(MIN_LOADING_MS)
  })
  it('holds for what is left of the minimum', () => {
    expect(holdRemaining(1000, 1000)).toBe(500)
    expect(holdRemaining(1000, 1200)).toBe(300)
  })
  it('never holds a negative time', () => {
    expect(holdRemaining(1000, 1500)).toBe(0)
    expect(holdRemaining(1000, 5000)).toBe(0)
  })
})
