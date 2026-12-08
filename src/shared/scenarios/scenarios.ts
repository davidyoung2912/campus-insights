import type { PropertySummary } from '../api/types'

/** The screens that offer a scenario switcher (one per persona workspace that has the context bar). */
export type ScenarioArea = 'leasing' | 'finance' | 'facilities' | 'marketing' | 'procurement' | 'asset' | 'development' | 'partnerships' | 'home' | 'pricing' | 'turns'

/**
 * A scenario from the synthetic catalogue (`docs/03_...`, SCN-001 to SCN-015), for the demo switcher. Each one is a pointer to a property plus the catalogue's expected insight: the
 * data behind it is the seed's property profile (`db/seed/01-synthetic-seed.sql`), not a separate dataset. Every one is fictional.
 */
export interface Scenario {
  code: string
  title: string
  propertyCode: string
  /** What the screen should show when this property is selected (the catalogue's "expected insight"). */
  expected: string
  /** The screens that list it. */
  areas: readonly ScenarioArea[]
}

export const SCENARIOS: readonly Scenario[] = [
  { code: 'SCN-001', title: 'Strong demand, weak application conversion', propertyCode: 'W-004', areas: ['leasing'], expected: 'Prospect volume is up but conversion to applications and leases falls: look at the funnel table and stage aging, not at more marketing.' },
  { code: 'SCN-005', title: 'Leasing pace below target', propertyCode: 'E-004', areas: ['leasing', 'marketing', 'pricing'], expected: 'Pace lags both the target and the same point last year, with new competing supply nearby. Rent and concessions, not only spend, are the levers to compare.' },
  { code: 'SCN-003', title: 'Renewal retention deterioration', propertyCode: 'S-002', areas: ['leasing'], expected: 'Offers go out on time but acceptance and executed renewals fall cohort after cohort: separate offer coverage from acceptance (see Renewals and rent).' },
  { code: 'SCN-009', title: 'High cancellation after execution', propertyCode: 'E-002', areas: ['leasing'], expected: 'Executed leases look strong but net leased beds are lower: cancellations explain the gap.' },
  { code: 'SCN-011', title: 'Successful renewal intervention', propertyCode: 'E-001', areas: ['leasing'], expected: 'Renewal conversion improves against the matched earlier cohorts; the change is descriptive, not proof of cause (see Renewals and rent).' },
  { code: 'SCN-015', title: 'Lease-up asset, not a stabilised peer', propertyCode: 'W-003', areas: ['leasing', 'asset'], expected: 'Lower occupancy and NOI are expected while the property fills; judge it on its lease-up trajectory, not against stabilised peers.' },
  { code: 'SCN-002', title: 'High occupancy, deteriorating NOI', propertyCode: 'W-002', areas: ['finance', 'procurement', 'asset', 'home'], expected: 'Occupancy stays high but NOI runs under budget: utilities, repairs and contract services grow faster than revenue. Occupancy alone is not success.' },
  { code: 'SCN-004', title: 'Delayed unit turns', propertyCode: 'C-003', areas: ['facilities', 'home', 'turns'], expected: 'Turns take longer than at its peers and the work order backlog and repairs cost are high: beds may not be ready for move-in.' },
  { code: 'SCN-006', title: 'Utility expense anomaly', propertyCode: 'S-003', areas: ['finance', 'facilities', 'procurement'], expected: 'Utilities jump from June 2026 well above the seasonal level. Only cost is known, so call it a cost anomaly, not a usage one.' },
  { code: 'SCN-007', title: 'P3 obligation approaching due date', propertyCode: 'C-001', areas: ['partnerships'], expected: 'A partner report and a capital milestone are due soon with evidence incomplete: show owner, due date and evidence status.' },
  { code: 'SCN-008', title: 'Capital project cost and schedule overrun', propertyCode: 'C-004', areas: ['development', 'home'], expected: 'Forecast at completion exceeds the approved budget and a critical milestone slips. Pending changes are shown apart from the approved budget.' },
  { code: 'SCN-012', title: 'Stable now, market context worsening', propertyCode: 'W-001', areas: ['asset'], expected: 'Occupancy and NOI are steady, with pace easing slightly. Market and enrolment indicators are not in the demo data, so treat this as a watch item.' },
  { code: 'SCN-014', title: 'High marketing spend, low outcome', propertyCode: 'S-001', areas: ['marketing'], expected: 'Spend and lead count rise but applications and leases do not keep up: read cost per lease, not cost per lead. Attribution is first-source only.' },
]

export interface ScenarioChoice extends Scenario {
  /** The property's public id, when the signed-in user may see it; otherwise the scenario is offered as unavailable. */
  propertyId?: string
  propertyName?: string
}

/** The scenarios a screen lists, matched to the properties this user's scope contains. Out-of-scope properties are kept in the list but cannot be selected. */
export function scenarioChoices(properties: readonly PropertySummary[], area: ScenarioArea): ScenarioChoice[] {
  return SCENARIOS.filter((s) => s.areas.includes(area)).map((s) => {
    const p = properties.find((x) => x.propertyCode === s.propertyCode)
    return { ...s, propertyId: p?.propertyId, propertyName: p?.propertyName }
  })
}

/** Which scenario, if any, the current property selection shows. */
export const activeScenario = (choices: readonly ScenarioChoice[], propertyId: string | undefined): ScenarioChoice | undefined =>
  propertyId ? choices.find((c) => c.propertyId === propertyId) : undefined
