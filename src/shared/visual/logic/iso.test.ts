import { describe, expect, it } from 'vitest'
import { block, drawOrder, heights, project, tiltStep, viewBox, TILTS } from './iso'

describe('depth engine', () => {
  it('draws equal values at equal measured heights, wherever they stand and from every view', () => {
    const [h1, h2, h3] = heights([40, 40, 80], 100)
    for (const tilt of TILTS) {
      const a = block(0, 0, 20, 20, h1!, tilt)
      const b = block(300, -300, 20, 20, h2!, tilt)
      expect(a.height).toBeCloseTo(b.height, 1)
      expect(a.height).toBeCloseTo(h1!, 1)
      expect(block(0, 0, 20, 20, h3!, tilt).height).toBeCloseTo(2 * a.height, 1)
    }
  })
  it('measures from zero and gives a missing value no height', () => {
    expect(heights([0, null, undefined, -5, 10], 50)).toEqual([0, 0, 0, 0, 50])
    expect(heights([0], 50)).toEqual([0])
  })
  it('keeps height straight up on screen', () => {
    expect(project(10, 10, 30).x).toBe(project(10, 10, 0).x)
    expect(project(10, 10, 0).y - project(10, 10, 30).y).toBe(30)
  })
  it('draws the furthest first and steps the tilt between three views', () => {
    expect(drawOrder([{ gx: 5, gy: 5 }, { gx: 0, gy: 0 }])[0]).toEqual({ gx: 0, gy: 0 })
    expect(tiltStep('centre', 1)).toBe('right')
    expect(tiltStep('right', 1)).toBe('right')
    expect(tiltStep('left', -1)).toBe('left')
  })
  it('frames every block', () => {
    const [x, y, w, h] = viewBox([block(0, 0, 10, 10, 20)], 0, 0).split(' ').map(Number)
    expect([x, y]).toEqual([-10, -20])
    expect(w).toBe(20)
    expect(h).toBe(30)
    expect(viewBox([])).toBe('0 0 1 1')
  })
})
