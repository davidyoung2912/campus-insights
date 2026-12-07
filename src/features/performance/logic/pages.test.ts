import { describe, expect, it } from 'vitest'
import { defaultView, isPropertyId, viewFrom } from './pages'
import { activeScenario, scenarioChoices, SCENARIOS } from './scenarios'
import type { PropertySummary } from '../../../shared/api/types'

describe('views', () => {
  it('starts a regional manager at the regional briefing', () => {
    expect(defaultView('REGIONAL_MANAGER')).toBe('regional')
    expect(defaultView('LEASING_ANALYST')).toBe('leasing')
    expect(defaultView(null)).toBe('leasing')
  })
  it('lets the address choose, ignoring anything unknown', () => {
    expect(viewFrom('leasing', 'REGIONAL_MANAGER')).toBe('leasing')
    expect(viewFrom('x', 'REGIONAL_MANAGER')).toBe('regional')
  })
  it('accepts only a GUID as a property id', () => {
    expect(isPropertyId('3f2504e0-4f89-11d3-9a0c-0305e82c3301')).toBe(true)
    expect(isPropertyId('12345')).toBe(false)
    expect(isPropertyId(undefined)).toBe(false)
  })
})

describe('scenarios', () => {
  const props = [{ propertyId: 'p-e4', propertyCode: 'E-004', propertyName: 'Foundry Lofts' }] as PropertySummary[]
  it('covers the four leasing scenarios', () => {
    expect(SCENARIOS.map((s) => s.code)).toEqual(['SCN-001', 'SCN-005', 'SCN-009', 'SCN-015'])
  })
  it('matches only the properties in scope', () => {
    const c = scenarioChoices(props)
    expect(c.find((x) => x.code === 'SCN-005')?.propertyId).toBe('p-e4')
    expect(c.find((x) => x.code === 'SCN-001')?.propertyId).toBeUndefined()
  })
  it('names the scenario a property selection shows', () => {
    const c = scenarioChoices(props)
    expect(activeScenario(c, 'p-e4')?.code).toBe('SCN-005')
    expect(activeScenario(c, undefined)).toBeUndefined()
  })
})
