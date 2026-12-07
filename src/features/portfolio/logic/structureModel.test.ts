import { describe, expect, it } from 'vitest'
import { configurationText, isIsoDate, lifecycleProblems, parseTargetValue, stateText, targetProblems, targetStatusView, targetValueText } from './structureModel'

describe('structure model', () => {
  it('words states and configurations and falls back to the code', () => {
    expect(stateText('LEASE_UP')).toBe('Lease-up')
    expect(stateText('X')).toBe('X')
    expect(configurationText('SCATTERED_SITE')).toBe('Scattered site')
  })
  it('formats target values by unit', () => {
    expect(targetValueText(94, 'PERCENT')).toBe('94%')
    expect(targetValueText(92.5, 'PERCENT')).toBe('92.5%')
    expect(targetValueText(2500000, 'CURRENCY')).toBe('2,500,000')
  })
  it('words target status', () => {
    expect(targetStatusView('PROPOSED').label).toBe('Waiting for approval')
    expect(targetStatusView('APPROVED').tone).toBe('good')
  })
  it('parses plain numbers only', () => {
    expect(parseTargetValue(' 94.5 ')).toBe(94.5)
    expect(parseTargetValue('-1')).toBeNull()
    expect(parseTargetValue('1e3')).toBeNull()
    expect(parseTargetValue('')).toBeNull()
  })
  it('checks real dates', () => {
    expect(isIsoDate('2026-02-29')).toBe(false)
    expect(isIsoDate('2028-02-29')).toBe(true)
  })
  it('checks a lifecycle form', () => {
    expect(lifecycleProblems({ state: 'STABILIZED', date: '2026-12-01', note: '' }, 'REPOSITIONING')).toEqual({})
    expect(Object.keys(lifecycleProblems({ state: 'STABILIZED', date: 'x', note: '' }, 'STABILIZED')).sort()).toEqual(['date', 'state'])
  })
  it('checks a target form', () => {
    expect(targetProblems({ year: '2026-27', metric: 'OCC-005', value: '94' })).toEqual({})
    expect(targetProblems({ year: '26', metric: '', value: '' })).toHaveProperty('year')
    expect(targetProblems({ year: '2026-27', metric: 'OCC-005', value: '120' })).toHaveProperty('value')
    expect(targetProblems({ year: '2026-27', metric: 'FIN-003', value: '2500000' })).toEqual({})
  })
})
