import { describe, expect, it } from 'vitest'
import type { DataScopeResult } from '../../../shared/api/types'
import { pivotText, smallGroupText, tieOutText } from './readings'
import type { Dataset } from './types'

const cell = (value: number | null, reason?: string) => ({ value, reason })
const row = (label: string, value: number | null, reason?: string) => ({ depth: 1, path: [{ key: label, label }], isOther: false, cells: [[cell(value, reason)]], total: [cell(value, reason)] })
const result = (rows: ReturnType<typeof row>[]) => ({
  fromDate: '2026-01-01', toDate: '2026-03-31', asOfDate: '2026-04-01', rows, grandTotal: [cell(100)], rowsTruncated: false,
  measures: [{ code: 'C', label: 'Cost', unit: 'COUNT', addsUp: true }],
}) as unknown as DataScopeResult
const dataset = { label: 'Incidents', minimumGroup: 5 } as unknown as Dataset

describe('DataScope page tools', () => {
  it('reads the largest and smallest rows with their share', () => {
    const text = pivotText(result([row('North', 25), row('South', 75), row('East', null)]))!
    expect(text).toContain('Largest: South, 75 (75.0% of the total)')
    expect(text).toContain('Smallest: North, 25 (25.0% of the total)')
  })

  it('counts hidden cells without saying what they hold', () => {
    const text = smallGroupText(dataset, result([row('North', null, 'SmallGroup'), row('South', 75)]))!
    expect(text).toContain('2 figures are hidden')
    expect(text).toContain('Rows with a hidden total: North.')
    expect(smallGroupText({ label: 'Leases' } as unknown as Dataset, result([]))).toBeNull()
  })

  it('says which figure differs', () => {
    const text = tieOutText(dataset, result([]), { status: 'DIFFERS', source: 'Finance', items: [{ measure: 'C', label: 'Cost', unit: 'COUNT', here: 2, there: 3, matches: false }] } as never)
    expect(text).toContain('differ from Finance')
    expect(text).toContain('Cost: here 2, there 3 (differs)')
  })
})
