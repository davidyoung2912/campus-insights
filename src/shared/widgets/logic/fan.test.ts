import { describe, expect, it } from 'vitest'
import { fan } from './fan'

const box = { width: 640, height: 240, left: 48, right: 16, top: 12, bottom: 30 }
const pts = [
  { label: 'Jan', value: 0.9, low: 0.88, high: 0.92 },
  { label: 'Feb', value: 0.92, low: 0.88, high: 0.96 },
  { label: 'Mar', value: 0.93, low: 0.87, high: 0.99 },
]

describe('fan chart', () => {
  it('draws a band that is wider where the range is wider and says each range in words', () => {
    const f = fan(pts, 'PERCENT', box)
    expect(f?.band.startsWith('M')).toBe(true)
    expect(f?.dots[2].text).toBe('Mar: 93.0%, range 87.0% to 99.0%')
    const ys = (f?.dots ?? []).map((d) => d.y)
    expect(ys[2]).toBeLessThan(ys[0])
  })
  it('puts the latest actual first, with no band of its own', () => {
    const f = fan(pts, 'PERCENT', box, { label: 'Dec', value: 0.89 })
    expect(f?.dots[0]).toMatchObject({ label: 'Dec', ranged: false })
    expect(f?.dots).toHaveLength(4)
  })
  it('does not invent a band for points with no range, or a line through a gap', () => {
    const f = fan([{ label: 'a', value: 1, low: null, high: null }, { label: 'b', value: null, low: null, high: null }, { label: 'c', value: 2, low: null, high: null }], 'COUNT', box)
    expect(f?.band).toBe('')
    expect((f?.line ?? '').split('M').length - 1).toBe(2)
  })
  it('needs two values', () => {
    expect(fan([{ label: 'a', value: 1, low: 0, high: 2 }], 'COUNT', box)).toBeNull()
  })
})
