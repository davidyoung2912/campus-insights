import { describe, expect, it } from 'vitest'
import { loadTable, needsAttention } from './ahead'

describe('ahead', () => {
  it('lays load out by duty and week', () => {
    const table = loadTable([
      { dutyCode: 'TURNS', dutyLabel: 'Turns', weekStart: '2027-01-04', count: 3 },
      { dutyCode: 'CLOSE', dutyLabel: 'Close', weekStart: '2026-12-28', count: 1 },
    ])
    expect(table.weeks).toEqual(['2026-12-28', '2027-01-04'])
    expect(table.rows.map((r) => [r.duty, r.counts])).toEqual([['CLOSE', [1, null]], ['TURNS', [null, 3]]])
  })

  it('keeps what is not on track', () => {
    expect(needsAttention([{ readiness: 'ON_TRACK' }, { readiness: 'NO_OWNER' }])).toEqual([{ readiness: 'NO_OWNER' }])
  })
})
