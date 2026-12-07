import { describe, expect, it } from 'vitest'
import { waterfall } from './waterfall'

const rows = [
  { step: 'Rent', impact: 50, budget: 0, actual: 0 },
  { step: 'Repairs', impact: -30, budget: 0, actual: 0 },
  { step: 'NOI variance', impact: 20, budget: 100, actual: 120 },
]
describe('waterfall', () => {
  it('floats each driver from the running level and ends at the actual', () => {
    const w = waterfall(rows)!
    expect(w.bars.map((b) => [b.kind, b.from, b.to])).toEqual([['start', 0, 100], ['up', 100, 150], ['down', 150, 120], ['end', 0, 120]])
    expect(w.reconciles).toBe(true)
    expect(w.max).toBe(150)
  })
  it('flags a bridge whose drivers do not reach the actual', () => {
    expect(waterfall([rows[0], { ...rows[2], actual: 200 }])!.reconciles).toBe(false)
  })
  it('makes no bridge from a missing value or too few rows', () => {
    expect(waterfall([rows[2]])).toBeNull()
    expect(waterfall([{ ...rows[0], impact: null }, rows[2]])).toBeNull()
    expect(waterfall([rows[0], { ...rows[2], budget: null }])).toBeNull()
  })
})
