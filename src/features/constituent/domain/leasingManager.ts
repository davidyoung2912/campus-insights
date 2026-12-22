/** The leasing manager's pages (LSG15): slugs and addresses. Every figure, flag and verdict is the server's (LeasingManagerService.cs and LeasingManagerRules.cs). */
export const MANAGER_SLUGS = {
  funnel: 'leasing-funnel-command-center',
  coverage: 'inventory-coverage-and-demand-fit',
  conversion: 'stage-conversion-and-leakage-analysis',
  response: 'response-time-and-service-level-monitor',
  capacity: 'leasing-staffing-and-tour-capacity-planner',
  fallout: 'cancellation-and-application-fallout-review',
  offers: 'concession-and-offer-policy-guardrails',
  sources: 'marketing-source-and-campaign-outcome-view',
  peers: 'property-and-peer-cohort-benchmarking',
  findings: 'mycroft-leasing-exception-review',
  plans: 'recovery-plan-and-outcome-tracking',
  brief: 'hudson-leasing-review-brief',
} as const

export type ManagerPage = keyof typeof MANAGER_SLUGS

export const MANAGER_TABS: Readonly<Record<ManagerPage, 'funnel' | 'team' | 'offers' | 'recovery'>> = {
  funnel: 'funnel', coverage: 'funnel', conversion: 'funnel', response: 'team', capacity: 'team', fallout: 'team',
  offers: 'offers', sources: 'offers', peers: 'offers', findings: 'recovery', plans: 'recovery', brief: 'recovery',
}

const FIRST: ReadonlySet<ManagerPage> = new Set(['funnel', 'response', 'offers', 'findings'])

const isManagerPage = (code: string): code is ManagerPage => Object.hasOwn(MANAGER_SLUGS, code)

/** The address of a manager page, keeping the property being looked at. An unknown page code goes to the funnel. */
export const managerRoute = (code: string, property?: string): string => {
  const page: ManagerPage = isManagerPage(code) ? code : 'funnel'
  const base = `/leasing/${MANAGER_TABS[page]}${FIRST.has(page) ? '' : `/${MANAGER_SLUGS[page]}`}`
  return property ? `${base}?property=${encodeURIComponent(property)}` : base
}

export const EXTRA_OPTIONS = [0, 2, 4, 6, 10].map((n) => ({ value: String(n), label: n === 0 ? 'No extra places' : `${n} more a week` }))
