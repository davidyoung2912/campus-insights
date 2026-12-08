import { describe, expect, it } from 'vitest'
import { builderQuery, builderRows, readBuilder } from './studioModel'

describe('report builder', () => {
  it('round-trips the choices through the address', () => {
    const query = builderQuery(['NOI', 'RENTABLE_BEDS'], 'REGION', 'PRIOR_YEAR')
    expect(readBuilder(new URLSearchParams(query))).toEqual({ measures: ['NOI', 'RENTABLE_BEDS'], groupBy: 'REGION', compare: 'PRIOR_YEAR' })
  })
  it('says there is no figure rather than showing zero', () => {
    const rows = builderRows({ asOfDate: '2026-12-01', groupBy: 'PROPERTY', basis: '', columns: [{ key: 'a', label: 'A', unit: 'COUNT' }], rows: [{ name: 'X', values: { a: null } }] })
    expect(rows).toEqual([{ name: 'X', cells: ['No figure'] }])
  })
})
