import { describe, expect, it } from 'vitest'
import { stepInFrom } from './explain'
import { defaultAnalysis } from './spec'
import { emptyTrail, outline, stepLabel, visit } from './trail'
import type { Dataset } from './types'

const d = {
  code: 'RESULTS', label: 'Operating results',
  dimensions: ['PROPERTY', 'ACCOUNT', 'MONTH'].map((code) => ({ code, label: code, group: 'WHAT', kind: 'CODE', synonyms: [] })),
  measures: [{ code: 'EXPENSE', label: 'Operating expense', unit: 'CURRENCY', addsUp: true, comparable: true }],
  compares: ['BUDGET'], lenses: [],
} as unknown as Dataset
const limits = { maxRowDimensions: 3, maxColumnDimensions: 2, maxMeasures: 8, maxRows: 500, maxColumns: 24 }

const go = (t: typeof emptyTrail, address: string) => visit(t, address, () => address)

describe('the trail', () => {
  it('rewinds instead of repeating, and branches without losing anything', () => {
    let t = go(go(go(emptyTrail, 'a'), 'b'), 'c')
    t = go(t, 'b')
    expect(t.steps).toHaveLength(3)
    t = go(t, 'd')
    expect(t.steps.map((s) => s.address)).toEqual(['a', 'b', 'c', 'd'])
    expect(outline(t).map((x) => [x.step.address, x.level])).toEqual([['a', 0], ['b', 0], ['d', 1], ['c', 0]])
  })
  it('says a step in words, with a member by name', () => {
    const before = defaultAnalysis(d)
    const after = stepInFrom(before, 'ACCOUNT', '5100', 'EXPENSE', 'BUDGET', 'MONTH', limits)
    expect(after).toMatchObject({ rows: ['MONTH'], compare: 'BUDGET', filters: [{ dimension: 'ACCOUNT', values: ['5100'] }] })
    expect(stepLabel(d, before, after, new Map([['ACCOUNT:5100', 'Utilities']]))).toBe('Narrowed to Utilities')
    expect(stepLabel(d, undefined, before, new Map())).toBe('Started with operating results')
  })
})
