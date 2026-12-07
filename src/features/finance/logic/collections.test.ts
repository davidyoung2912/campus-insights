import { describe, expect, it } from 'vitest'
import { accuracyText, monthText, percentText } from './collections'

describe('collections words', () => {
  it('words a month without a time zone shift', () => expect(monthText('2026-12-01')).toBe('Dec 2026'))
  it('words a share or says there is none', () => {
    expect(percentText(0.2018)).toBe('20.2%')
    expect(percentText(null)).toBe('no value')
  })
  it('explains the backtest', () => {
    expect(accuracyText(0.2018, 3)).toMatch(/3 earlier months.*20\.2%/)
    expect(accuracyText(0.1, 1)).toMatch(/1 earlier month,/)
    expect(accuracyText(null, 0)).toMatch(/Not enough history/)
    expect(accuracyText(null, 2)).toMatch(/no cash/)
  })
})
