import type { PropertySummary } from '../../../shared/api/types'

/** A leasing scenario from the synthetic catalogue (`docs/03_...`, section 6), for the demo switcher. Every one is fictional. */
export interface Scenario {
  code: string
  title: string
  propertyCode: string
  /** What the dashboard should show when this property is selected (the catalogue's "expected insight"). */
  expected: string
}

export const SCENARIOS: readonly Scenario[] = [
  { code: 'SCN-001', title: 'Strong demand, weak application conversion', propertyCode: 'W-004', expected: 'Prospect volume is up but conversion to applications and leases falls: look at the funnel table and stage aging, not at more marketing.' },
  { code: 'SCN-005', title: 'Leasing pace below target', propertyCode: 'E-004', expected: 'Pace lags both the target and the same point last year, with new competing supply nearby.' },
  { code: 'SCN-009', title: 'High cancellation after execution', propertyCode: 'E-002', expected: 'Executed leases look strong but net leased beds are lower: cancellations explain the gap.' },
  { code: 'SCN-015', title: 'Lease-up asset, not a stabilised peer', propertyCode: 'W-003', expected: 'Lower occupancy is expected while the property fills; judge it on its lease-up trajectory, not against stabilised peers.' },
]

export interface ScenarioChoice extends Scenario {
  /** The property's public id, when the signed-in user may see it; otherwise the scenario is offered as unavailable. */
  propertyId?: string
  propertyName?: string
}

/** The scenarios matched to the properties this user's scope contains. Out-of-scope properties are kept in the list but cannot be selected. */
export function scenarioChoices(properties: readonly PropertySummary[]): ScenarioChoice[] {
  return SCENARIOS.map((s) => {
    const p = properties.find((x) => x.propertyCode === s.propertyCode)
    return { ...s, propertyId: p?.propertyId, propertyName: p?.propertyName }
  })
}

/** Which scenario, if any, the current property selection shows. */
export const activeScenario = (choices: readonly ScenarioChoice[], propertyId: string | undefined): ScenarioChoice | undefined =>
  propertyId ? choices.find((c) => c.propertyId === propertyId) : undefined
