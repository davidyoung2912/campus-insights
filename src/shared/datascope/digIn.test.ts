import { describe, expect, it } from 'vitest'
import type { DataScopeDatasetData } from '../api/types'
import { digInAddress, monthRange } from './digIn'

const datasets = [{ code: 'WORK', measures: [{ code: 'OPEN', metricCode: 'MNT-001' }, { code: 'DAYS', metricCode: 'MNT-004' }] }] as unknown as DataScopeDatasetData[]
const read = (address: string | null) => new URLSearchParams(address!.split('?')[1])

describe('dig in', () => {
  it('offers nothing for a figure no dataset measures', () => {
    expect(digInAddress(datasets, 'OCC-005', {})).toBeNull()
    expect(digInAddress(datasets, undefined, {})).toBeNull()
  })

  it('takes the property and the month, over the region', () => {
    const p = read(digInAddress(datasets, 'MNT-004', { regionId: 'R', propertyId: 'P1', month: '2026-02-01' }))
    expect([p.get('m'), p.get('r'), p.get('f'), p.get('b'), p.get('from'), p.get('to')]).toEqual(['DAYS', 'CATEGORY', 'PROPERTY~p1', 'COMPLETED', '2026-02-01', '2026-02-28'])
  })

  it('counts open work whenever it was opened, from the server date', () => {
    const p = read(digInAddress(datasets, 'MNT-001', { month: '2026-06' }, '2026-12-23T09:00:00Z'))
    expect(p.get('from')).toBe('2022-01-18')
    expect(p.get('to')).toBeNull()
  })

  it('reads only calendar months', () => {
    expect(monthRange('2028-02')).toEqual({ from: '2028-02-01', to: '2028-02-29' })
    expect(monthRange('2026-13')).toBeNull()
    expect(monthRange('S-003')).toBeNull()
  })
})
