import { describe, expect, it } from 'vitest'
import { multiplesPanels } from './multiples'

const months = ['2026-01', '2026-02', '2026-03', '2026-04']
const mk = (id: string, ys: (number | null)[], unit = 'COUNT') => ({ id, name: id, unit, points: ys.map((y, i) => ({ x: months[i], y, label: `M${i + 1}` })) })

describe('small multiples', () => {
  it('makes one panel per series with latest, change and range in words', () => {
    const m = multiplesPanels([mk('a', [1, 5, 3, 4]), mk('b', [2, 2, 2, 8])])
    expect(m?.panels).toHaveLength(2)
    expect(m?.panels[0].text).toBe('a: latest 4 at M4, +3 since M1; highest 5 (M2), lowest 1 (M1).')
    expect(m?.shared).toBe(true)
  })
  it('shares one scale for one unit, so a bigger series sits higher', () => {
    const m = multiplesPanels([mk('small', [1, 1, 1, 1]), mk('big', [9, 9, 9, 9])])
    expect((m?.panels[1].last?.y ?? 0)).toBeLessThan(m?.panels[0].last?.y ?? 0)
  })
  it('scales each panel alone when units differ and says so', () => {
    const m = multiplesPanels([mk('a', [1, 2, 3, 4]), mk('b', [0.1, 0.2, 0.3, 0.4], 'PERCENT')])
    expect(m?.shared).toBe(false)
  })
  it('leaves a gap for a missing value and refuses too few or too many', () => {
    const m = multiplesPanels([mk('a', [1, null, 3, 4]), mk('b', [1, 2, 3, 4])])
    expect((m?.panels[0].line ?? '').split('M').length - 1).toBe(2)
    expect(multiplesPanels([mk('a', [1, 2, 3, 4])])).toBeNull()
    expect(multiplesPanels(Array.from({ length: 10 }, (_, i) => mk(`s${i}`, [1, 2, 3, 4])))).toBeNull()
  })
})
