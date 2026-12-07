import { describe, expect, it } from 'vitest'
import { scatter } from './scatter'

const s = (pts: { x: number | string; y: number | null }[]) => ({ id: 's', name: 's', points: pts.map((p, i) => ({ ...p, label: `P${i}` })) })
describe('scatter', () => {
  it('places higher values further right and higher up, inside the box', () => {
    const r = scatter(s([{ x: 1, y: 1 }, { x: 2, y: 2 }, { x: 3, y: 3 }]), 300, 200)!
    expect(r.dots[0].cx).toBeLessThan(r.dots[2].cx)
    expect(r.dots[0].cy).toBeGreaterThan(r.dots[2].cy)
    for (const d of r.dots) { expect(d.cx).toBeGreaterThan(0); expect(d.cx).toBeLessThan(300); expect(d.cy).toBeGreaterThan(0); expect(d.cy).toBeLessThan(200) }
  })
  it('drops a point missing either value, and makes no plot from fewer than two', () => {
    expect(scatter(s([{ x: 1, y: 1 }, { x: 2, y: null }, { x: 'n/a', y: 3 }]), 300, 200)).toBeNull()
    expect(scatter(s([{ x: 1, y: 1 }, { x: 2, y: null }, { x: 3, y: 3 }]), 300, 200)!.dots).toHaveLength(2)
  })
  it('copes with all-equal values', () => {
    expect(scatter(s([{ x: 5, y: 5 }, { x: 5, y: 5 }]), 300, 200)!.dots.every((d) => Number.isFinite(d.cx) && Number.isFinite(d.cy))).toBe(true)
  })
})
