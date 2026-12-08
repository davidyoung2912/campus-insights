import { describe, expect, it } from 'vitest'
import { EMPTY_FORM, formatDelta, formatLineValue, formProblems, hasProblems, handedForm, toRequest } from './scenarioModel'

describe('scenario form', () => {
  it('accepts the starting form without a name for working out, and needs one to save', () => {
    expect(hasProblems(formProblems(EMPTY_FORM, false))).toBe(false)
    expect(formProblems(EMPTY_FORM, true).name).toBeDefined()
  })
  it('refuses values outside the limits and non-numbers', () => {
    expect(formProblems({ ...EMPTY_FORM, paceShift: '26' }, false).paceShift).toBeDefined()
    expect(formProblems({ ...EMPTY_FORM, rentChange: '-21' }, false).rentChange).toBeDefined()
    expect(formProblems({ ...EMPTY_FORM, offlineBeds: '1.5' }, false).offlineBeds).toBeDefined()
    expect(formProblems({ ...EMPTY_FORM, paceShift: '' }, false).paceShift).toBeDefined()
    expect(hasProblems(formProblems({ ...EMPTY_FORM, paceShift: '-25', rentChange: '20' }, false))).toBe(false)
  })
  it('builds the request, naming it only when saving', () => {
    expect(toRequest({ name: ' Slow ', paceShift: '-5', rentChange: '2', offlineBeds: '10' }, true)).toEqual({ name: 'Slow', paceShiftPoints: -5, rentChangePercent: 2, offlineBeds: 10 })
    expect(toRequest({ name: 'x', paceShift: '1', rentChange: '0', offlineBeds: '0' }, false)).not.toHaveProperty('name')
  })
  it('formats values and signed changes in their unit', () => {
    expect(formatLineValue('PERCENT', 0.8)).toBe('80.0%')
    expect(formatLineValue('CURRENCY', 6400000, 'USD')).toBe('6,400,000 USD')
    expect(formatLineValue('BEDS', undefined)).toBe('n/a')
    const line = (unit: string, delta?: number) => ({ key: 'k', label: 'l', unit, delta })
    expect(formatDelta(line('PERCENT', -0.05))).toBe('-5.0 points')
    expect(formatDelta(line('BEDS', 50))).toBe('+50')
    expect(formatDelta(line('CURRENCY', -400000), 'USD')).toBe('-400,000 USD')
    expect(formatDelta(line('BEDS', 0))).toBe('no change')
    expect(formatDelta(line('BEDS'))).toBe('n/a')
  })
})

describe('handedForm', () => {
  it('takes a pace change within the limits and nothing else', () => {
    expect(handedForm({ paceShiftPoints: -5 }).paceShift).toBe('-5')
    expect(handedForm({ paceShiftPoints: 99 }).paceShift).toBe('0')
    expect(handedForm(null).paceShift).toBe('0')
  })
})
