import { describe, expect, it } from 'vitest'
import { followUp, limitFrom, watchable } from './followUp'
import type { Analysis } from './spec'
import type { Dataset } from './types'

const d = {
  code: 'WORK', label: 'Maintenance work', snapshot: false,
  dimensions: [{ code: 'PROPERTY', label: 'Property' }, { code: 'VENDOR', label: 'Vendor' }],
  measures: [{ code: 'COST', label: 'Completed cost', comparable: true }, { code: 'OPEN', label: 'Still open', comparable: false }],
} as unknown as Dataset
const a: Analysis = { dataset: 'WORK', rows: ['VENDOR'], columns: [], measures: ['COST', 'OPEN'], filters: [{ dimension: 'PROPERTY', values: ['p1'] }], view: 'table' }

describe('followUp', () => {
  it('says what was looked at, and chooses the property when there is one', () => {
    const draft = followUp(d, a, new Map([['PROPERTY:p1', 'The Summit']]), 'Jan to Nov')
    expect(draft.title).toBe('Follow up: Completed cost, Still open by Vendor')
    expect(draft.details).toContain('Period: Jan to Nov.')
    expect(draft.details).toContain('Property: The Summit.')
    expect(draft.propertyId).toBe('p1')
    expect(followUp(d, { ...a, filters: [{ dimension: 'PROPERTY', values: ['p1', 'p2'] }] }, new Map()).propertyId).toBeUndefined()
  })

  it('watches only figures that can be read month by month', () => {
    expect(watchable(d, a).map((m) => m.code)).toEqual(['COST'])
    expect(watchable({ ...d, snapshot: true }, a)).toHaveLength(2)
    expect(watchable({ ...d, dimensions: [] }, a)).toEqual([])
  })

  it('reads a percentage as a ratio', () => {
    expect(limitFrom('PERCENT', '92.5%')).toBeCloseTo(0.925)
    expect(limitFrom('CURRENCY', '1,500')).toBe(1500)
    expect(limitFrom('CURRENCY', ' ')).toBeUndefined()
    expect(limitFrom('CURRENCY', 'lots')).toBeUndefined()
  })
})
