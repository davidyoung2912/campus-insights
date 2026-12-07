import { describe, expect, it } from 'vitest'
import { safeFileName, seriesToTsv } from './chartExport'

describe('chart export text', () => {
  it('makes a safe file name', () => {
    expect(safeFileName('Net leased beds: 2026/27 (all)')).toBe('net-leased-beds-2026-27-all')
    expect(safeFileName('???')).toBe('chart')
    expect(safeFileName('x'.repeat(90)).length).toBe(60)
  })
  it('writes a table with a gap as "No value", not zero', () => {
    const t = seriesToTsv([{ id: 'a', name: 'Beds', unit: 'COUNT', points: [{ x: '2026-01', y: 1200, label: 'Jan' }, { x: '2026-02', y: null, label: 'Feb' }] }])
    expect(t).toBe('Period\tBeds\nJan\t1,200\nFeb\tNo value')
  })
  it('keeps tabs and line breaks out of cells', () => {
    expect(seriesToTsv([{ id: 'a', name: 'A\tB', points: [{ x: 'x', y: 1, label: 'l\nm' }] }]).split('\n')).toHaveLength(2)
  })
})
