import { describe, expect, it } from 'vitest'
import type { DataScopeLookCard } from '../../../shared/api/types'
import { fromSpec, lookText, monthText } from './ask'
import type { Dataset } from './types'

const dimension = (code: string) => ({ code, label: code, group: 'WHAT', kind: 'CODE', synonyms: [] })
const work = {
  code: 'WORK', label: 'Maintenance work', description: '', defaultBasis: 'OPENED', bases: ['OPENED'], monthGrain: false, compares: ['PRIOR_YEAR'], lenses: [],
  dimensions: [dimension('PROPERTY'), dimension('VENDOR'), dimension('CATEGORY')],
  measures: [{ code: 'ORDERS', label: 'Work orders', unit: 'COUNT', better: 'NONE', addsUp: true, formula: '', comparable: true }],
} as Dataset
const limits = { maxRowDimensions: 3, maxColumnDimensions: 2, maxMeasures: 8, maxRows: 500, maxColumns: 24 }

describe('a spec from the server', () => {
  it('becomes the analysis on screen', () => {
    const a = fromSpec({ dataset: 'WORK', rows: ['VENDOR'], measures: ['ORDERS'], filters: [{ dimension: 'CATEGORY', values: ['HVAC'] }], period: { from: '2026-06-01' }, top: null }, [work], limits)
    expect(a).toMatchObject({ dataset: 'WORK', rows: ['VENDOR'], measures: ['ORDERS'], filters: [{ dimension: 'CATEGORY', values: ['HVAC'] }], from: '2026-06-01', view: 'table' })
  })

  it('is refused for a dataset the person does not have, and drops unknown fields', () => {
    expect(fromSpec({ dataset: 'RESULTS', measures: ['NOI'] }, [work], limits)).toBeNull()
    expect(fromSpec({ dataset: 'WORK', rows: ['NOPE', 'VENDOR'], measures: ['ORDERS'] }, [work], limits)?.rows).toEqual(['VENDOR'])
  })
})

describe('a card', () => {
  const card: DataScopeLookCard = { kind: 'RUN', measure: 'ORDERS', measureLabel: 'Work orders', unit: 'COUNT', key: 'a', label: 'Alder House', value: 12, other: 4, direction: 'UP', months: 3, fromMonth: '2026-07', toMonth: '2026-10', spec: { dataset: 'WORK', measures: ['ORDERS'] } }

  it('says where, with the months written out', () => {
    expect(lookText(card)).toBe('Alder House: work orders has risen 3 months in a row, from 4 in Jul 2026 to 12 in Oct 2026.')
    expect(lookText({ ...card, kind: 'GAP' })).toBe('Alder House: work orders 12, where the middle property is at 4.')
    expect(monthText('2025-01')).toBe('Jan 2025')
  })
})
