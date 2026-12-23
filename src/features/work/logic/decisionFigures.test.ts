import { describe, expect, it } from 'vitest'
import { emptyFigure, figureRequests, figureText } from './decisionFigures'

describe('decision figures', () => {
  it('writes each unit', () => {
    expect(figureText(48000, 'CURRENCY')).toBe('$48,000')
    expect(figureText(-5, 'CURRENCY')).toBe('-$5')
    expect(figureText(4.5, 'PERCENT')).toBe('4.5%')
    expect(figureText(1, 'DAYS')).toBe('1 day')
  })
  it('sends only rows that were filled in for options that exist', () => {
    const row = { option: '2', label: ' Leases ', unit: 'NUMBER', projected: '10', basis: 'Last year' }
    expect(figureRequests([emptyFigure(), row, { ...row, option: '3' }], 2)).toEqual([{ option: 2, label: 'Leases', unit: 'NUMBER', projected: 10, basis: 'Last year' }])
  })
})
