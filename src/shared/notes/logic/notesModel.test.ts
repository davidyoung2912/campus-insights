import { describe, expect, it } from 'vitest'
import { isMetricCode, monthStart, noteProblems } from './notesModel'

describe('notes model', () => {
  it('recognises metric codes', () => {
    expect(isMetricCode('OCC-005')).toBe(true)
    expect(isMetricCode(' occ-005 ')).toBe(true)
    expect(isMetricCode('OCC5')).toBe(false)
  })
  it('turns a month into its first day', () => {
    expect(monthStart('2026-11')).toBe('2026-11-01')
    expect(monthStart('2026-13')).toBeNull()
    expect(monthStart('Nov 2026')).toBeNull()
  })
  it('checks a note', () => {
    expect(noteProblems({ body: 'Dip explained', metric: '', month: '' })).toEqual({})
    expect(Object.keys(noteProblems({ body: ' ', metric: 'zz', month: '2026-99' })).sort()).toEqual(['body', 'metric', 'month'])
    expect(noteProblems({ body: 'x'.repeat(1001), metric: '', month: '' })).toHaveProperty('body')
  })
})
