import { describe, expect, it } from 'vitest'
import { isRecordKind, recordText } from './record'

describe('record values', () => {
  it('shows a missing value as a dash, not zero', () => {
    for (const format of ['TEXT', 'NUMBER', 'MONEY', 'PERCENT', 'DATE']) expect(recordText(format, {})).toBe('—')
    expect(recordText('NUMBER', { number: 0 })).toBe('0')
  })

  it('reads money, ratios and codes', () => {
    expect(recordText('MONEY', { number: 1250 })).toBe('$1,250')
    expect(recordText('PERCENT', { number: 0.062 })).toBe('6.2%')
    expect(recordText('TEXT', { text: 'IN_PROGRESS' })).toBe('In progress')
    expect(recordText('TEXT', { text: 'E001-B1' })).toBe('E001-B1')
  })

  it('knows the kinds that have a page', () => {
    expect(isRecordKind('unit')).toBe(true)
    expect(isRecordKind('lead')).toBe(false)
    expect(isRecordKind(undefined)).toBe(false)
  })
})
