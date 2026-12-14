import { describe, expect, it } from 'vitest'
import { MAX_TILT_DEG, tiltFor } from './cardTilt'

describe('tiltFor', () => {
  it('is flat in the middle', () => { expect(tiltFor(50, 50, 100, 100)).toEqual({ rx: 0, ry: 0, mx: 50, my: 50 }) })
  it('never passes the limit', () => {
    const t = tiltFor(500, -500, 100, 100)
    expect(Math.abs(t.rx)).toBeLessThanOrEqual(MAX_TILT_DEG)
    expect(Math.abs(t.ry)).toBeLessThanOrEqual(MAX_TILT_DEG)
  })
  it('turns toward the pointer', () => { expect(tiltFor(100, 0, 100, 100)).toMatchObject({ ry: MAX_TILT_DEG, rx: MAX_TILT_DEG }) })
  it('copes with an empty box', () => { expect(tiltFor(1, 1, 0, 0).rx).toBe(0) })
})
