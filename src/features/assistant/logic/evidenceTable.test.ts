import { describe, expect, it } from 'vitest'
import type { AiEvidenceTable } from '../../../shared/api/types'
import { detailOf, evidenceCount, rowRoute, visibleTables } from './evidenceTable'

const table = (rows: AiEvidenceTable['rows']): AiEvidenceTable => ({ title: 'T', basis: 'As of 2026-12-14', rows })

describe('evidence tables', () => {
  it('shows only tables with rows, at most three', () => {
    const rows = [{ label: 'KNOWN' as const, item: 'A', value: '90.0%' }]
    expect(visibleTables(undefined)).toEqual([])
    expect(visibleTables([table([]), table(rows)])).toHaveLength(1)
    expect(visibleTables([table(rows), table(rows), table(rows), table(rows)])).toHaveLength(3)
  })
  it('opens a route only when it is a plain in-app path', () => {
    expect(rowRoute({ label: 'KNOWN', item: 'A', value: '1', route: '/performance/properties/abc' })).toBe('/performance/properties/abc')
    expect(rowRoute({ label: 'KNOWN', item: 'A', value: '1', route: '//evil.example' })).toBeNull()
    expect(rowRoute({ label: 'KNOWN', item: 'A', value: '1', route: 'https://evil.example' })).toBeNull()
    expect(rowRoute({ label: 'KNOWN', item: 'A', value: '1' })).toBeNull()
  })
  it('joins what a value is set against and the note', () => {
    expect(detailOf({ label: 'KNOWN', item: 'A', value: '1', against: '500 of 600 beds', note: 'Not like for like.' })).toBe('500 of 600 beds. Not like for like')
    expect(detailOf({ label: 'KNOWN', item: 'A', value: '1', against: null, note: null })).toBe('')
  })
  it('counts rows across tables', () => {
    expect(evidenceCount([table([{ label: 'KNOWN', item: 'A', value: '1' }]), table([{ label: 'INDICATED', item: 'B', value: '2' }, { label: 'KNOWN', item: 'C', value: '3' }])])).toBe(3)
  })
})
