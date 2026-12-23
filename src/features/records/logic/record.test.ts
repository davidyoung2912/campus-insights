import { describe, expect, it } from 'vitest'
import { isRecordKind, recordSubject, recordText } from './record'

describe('a record as the tool subject', () => {
  const of = (kind: string, subtitle: string) => recordSubject({ kind, recordId: 'id-1', title: 'T', subtitle, propertyId: 'prop-1' })
  it('picks equipment by its id with its property, and a vendor or deal by its code', () => {
    expect(of('equipment', 'HVAC, North')).toMatchObject({ id: 'id-1', choices: { record: 'id-1', property: 'prop-1' } })
    expect(of('vendor', 'V01')).toMatchObject({ type: 'vendor', id: 'V01' })
    expect(of('deal', 'D7, Northfield')).toMatchObject({ type: 'deal', id: 'D7', choices: { record: 'id-1', kind: 'deal' } })
    expect(of('lease', 'North, Fall')).toBeNull()
  })
})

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
