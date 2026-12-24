import { describe, expect, it, vi } from 'vitest'
import { pageMetrics } from './pageMetrics'

describe('pageMetrics', () => {
  it('lists each metric on screen once and forgets it when it leaves', () => {
    const listener = vi.fn()
    const stop = pageMetrics.subscribe(listener)
    const a = pageMetrics.report('a', { code: 'OCC-001', label: 'Occupancy' })
    const b = pageMetrics.report('b', { code: 'OCC-001', label: 'Occupancy again' })
    expect(pageMetrics.get()).toEqual([{ code: 'OCC-001', label: 'Occupancy' }])
    a()
    expect(pageMetrics.get()).toEqual([{ code: 'OCC-001', label: 'Occupancy again' }])
    b()
    expect(pageMetrics.get()).toEqual([])
    expect(listener).toHaveBeenCalledTimes(4)
    stop()
  })
})
