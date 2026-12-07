import { describe, expect, it } from 'vitest'
import type { PropertySummary } from '../api/types'
import { activeScenario, scenarioChoices, SCENARIOS, type ScenarioArea } from './scenarios'

const props = [{ propertyId: 'p-e4', propertyCode: 'E-004', propertyName: 'Foundry Lofts' }, { propertyId: 'p-w2', propertyCode: 'W-002', propertyName: 'Union Yard' }] as PropertySummary[]
const AREAS: ScenarioArea[] = ['leasing', 'finance', 'facilities', 'marketing', 'procurement', 'asset', 'development', 'partnerships', 'home']

describe('scenarios', () => {
  it('lists the six leasing and renewal scenarios on the leasing screen, in order', () => {
    expect(scenarioChoices([], 'leasing').map((s) => s.code)).toEqual(['SCN-001', 'SCN-005', 'SCN-003', 'SCN-009', 'SCN-011', 'SCN-015'])
  })
  it('gives every persona screen at least one scenario, and every scenario a screen and a distinct property', () => {
    for (const a of AREAS) expect(scenarioChoices([], a).length).toBeGreaterThan(0)
    expect(SCENARIOS.every((s) => s.areas.length > 0)).toBe(true)
    expect(new Set(SCENARIOS.map((s) => s.propertyCode)).size).toBe(SCENARIOS.length)
    expect(new Set(SCENARIOS.map((s) => s.code)).size).toBe(SCENARIOS.length)
  })
  it('lists a scenario on a screen only when its area says so', () => {
    expect(scenarioChoices([], 'finance').map((s) => s.code)).toEqual(['SCN-002', 'SCN-006'])
    expect(scenarioChoices([], 'development').map((s) => s.code)).toEqual(['SCN-008'])
    expect(scenarioChoices([], 'partnerships').map((s) => s.code)).toEqual(['SCN-007'])
  })
  it('matches only the properties in scope', () => {
    const c = scenarioChoices(props, 'leasing')
    expect(c.find((x) => x.code === 'SCN-005')?.propertyId).toBe('p-e4')
    expect(c.find((x) => x.code === 'SCN-001')?.propertyId).toBeUndefined()
    expect(scenarioChoices(props, 'finance').find((x) => x.code === 'SCN-002')?.propertyName).toBe('Union Yard')
  })
  it('names the scenario a property selection shows', () => {
    const c = scenarioChoices(props, 'leasing')
    expect(activeScenario(c, 'p-e4')?.code).toBe('SCN-005')
    expect(activeScenario(c, 'p-w2')).toBeUndefined()
    expect(activeScenario(c, undefined)).toBeUndefined()
  })
})
