import { describe, expect, it } from 'vitest'
import { radar } from './radar'

const mk = (id: string, ys: (number | null)[], unit = 'PERCENT') => ({ id, name: id, unit, points: ys.map((y, i) => ({ x: `k${i}`, y, label: `K${i}` })) })

describe('radar', () => {
  it('draws one polygon per series, further from the centre for a larger value', () => {
    const r = radar([mk('a', [0.2, 0.2, 0.2, 0.2]), mk('b', [0.8, 0.8, 0.8, 0.8])], 320)
    expect(r?.axes).toHaveLength(4)
    expect(r?.shapes).toHaveLength(2)
    const d = (s: number) => Math.hypot((r?.shapes[s].points[0].x ?? 0) - (r?.cx ?? 0), (r?.shapes[s].points[0].y ?? 0) - (r?.cy ?? 0))
    expect(d(1)).toBeGreaterThan(d(0))
    expect(r?.shapes[0].text).toContain('K0 20.0%')
  })
  it('does not fill a shape that has a missing axis value', () => {
    const r = radar([mk('a', [0.2, null, 0.2, 0.2])], 320)
    expect(r?.shapes[0].polygon).toBeNull()
    expect(r?.shapes[0].text).toContain('K1 no value')
  })
  it('refuses too few or too many axes, negatives and mixed units', () => {
    expect(radar([mk('a', [1, 2])], 320)).toBeNull()
    expect(radar([mk('a', Array.from({ length: 9 }, (_, i) => i))], 320)).toBeNull()
    expect(radar([mk('a', [1, -2, 3])], 320)).toBeNull()
    expect(radar([mk('a', [1, 2, 3]), mk('b', [1, 2, 3], 'COUNT')], 320)).toBeNull()
  })
  it('keeps the largest value inside the outer ring', () => {
    const r = radar([mk('a', [0.93, 0.5, 0.4])], 320)
    expect(r?.max).toBeGreaterThanOrEqual(0.93)
  })
})
