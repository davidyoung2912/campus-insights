/**
 * Quick tasks on Home (docs/home-and-alerts-plan.md, H1). Framework-free. A task is a page, a tool in the drawer or a saved view. Permissions only decide what is offered; the server
 * enforces them. A person's pins are kept per persona with the dashboard layouts, as codes only.
 */

export type TaskTarget =
  | { kind: 'route'; to: string; state?: Readonly<Record<string, unknown>> }
  | { kind: 'tool'; tool: string }
  | { kind: 'view'; moduleCode: string; filter: Readonly<Record<string, string>> }

export interface QuickTask {
  code: string
  label: string
  /** The name of its picture; the screen maps it to an icon. */
  icon: string
  target: TaskTarget
}

export interface PageTask {
  code: string
  label: string
  icon: string
  to: string
  state?: Readonly<Record<string, unknown>>
  /** Every one is required. */
  permissions: readonly string[]
}

const page = (code: string, label: string, icon: string, to: string, permissions: readonly string[] = [], state?: PageTask['state']): PageTask => ({ code, label, icon, to, permissions, state })

export const PAGE_TASKS: readonly PageTask[] = [
  page('new-action', 'New action', 'new', '/work', ['ACTIONS.WRITE'], { newAction: true }),
  page('my-actions', 'My actions', 'actions', '/work?tab=actions&view=mine', ['ACTIONS.WRITE']),
  page('overdue-actions', 'Overdue actions', 'overdue', '/work?tab=actions&view=overdue', ['ACTIONS.WRITE']),
  page('exceptions', 'Open exceptions', 'exceptions', '/work?tab=exceptions', ['PORTFOLIO.READ']),
  page('performance', 'Performance', 'performance', '/performance', ['PORTFOLIO.READ', 'LEASING.READ']),
  page('forecasts', 'Forecasts', 'forecasts', '/analysis', ['PORTFOLIO.READ', 'LEASING.READ']),
  page('finance', 'Finance workspace', 'finance', '/finance', ['FINANCE.READ']),
  page('asset', 'Asset watchlist', 'asset', '/asset', ['FINANCE.READ']),
  page('datascope', 'DataScope', 'facilities', '/datascope', ['DATASCOPE.USE', 'OPERATIONS.READ']),
  page('facilities', 'Facilities', 'facilities', '/facilities', ['OPERATIONS.READ']),
  page('marketing', 'Marketing workspace', 'marketing', '/marketing', ['LEASING.READ']),
  page('procurement', 'Procurement workspace', 'procurement', '/procurement', ['FINANCE.READ']),
  page('development', 'Capital projects', 'development', '/development', ['FINANCE.READ', 'OPERATIONS.READ']),
  page('partnerships', 'Open obligations', 'partnerships', '/partnerships', ['PARTNER.READ']),
  page('investor', 'Ownership reporting', 'investor', '/investor', ['INVESTOR.READ']),
  page('legal', 'Obligation register', 'legal', '/legal', ['LEGAL.READ']),
  page('pricing', 'Pricing', 'pricing', '/pricing', ['LEASING.READ']),
  page('collections', 'Resident collections', 'collections', '/collections', ['COLLECTIONS.WORK']),
  page('resident-comms', 'Resident communications', 'marketing', '/resident-comms', ['RESIDENTCOMMS.READ']),
  page('turns', 'Turn board', 'turns', '/turns', ['OPERATIONS.READ']),
  page('maintenance', 'Maintenance', 'facilities', '/maintenance', ['OPERATIONS.READ']),
  page('reviews', 'Reviews', 'reviews', '/reviews'),
  page('review-leads', 'Lead desk', 'leasing', '/reviews/leads', ['LEASING.READ']),
  page('review-renewals', 'Renewal desk', 'leasing', '/reviews/renewals', ['LEASING.READ']),
  page('review-assurance', 'Revenue assurance', 'finance', '/reviews/assurance', ['FINANCE.READ']),
  page('review-screening', 'Screening and guarantors', 'leasing', '/reviews/screening', ['SCREENING.READ']),
  page('review-changes', 'Lease changes', 'leasing', '/reviews/changes', ['LEASING.READ']),
  page('review-assignments', 'Room assignment', 'leasing', '/reviews/assignments', ['OPERATIONS.READ']),
  page('review-deposits', 'Security deposits', 'finance', '/reviews/deposits', ['PORTFOLIO.READ']),
  page('review-payments', 'Payments and cash timing', 'finance', '/reviews/payments', ['FINANCE.READ']),
  page('review-addons', 'Add-on revenue', 'finance', '/reviews/addons', ['PORTFOLIO.READ']),
  page('review-shortstays', 'Summer and short stays', 'leasing', '/reviews/shortstays', ['LEASING.READ']),
  page('review-movedays', 'Move-in days', 'facilities', '/reviews/movedays', ['OPERATIONS.READ']),
  page('review-contracts', 'Contracts and purchasing', 'procurement', '/reviews/contracts', ['FINANCE.READ']),
  page('review-utilities', 'Utilities', 'utilities', '/reviews/utilities', ['OPERATIONS.READ']),
  page('review-market', 'Market and demand', 'property', '/reviews/market', ['PORTFOLIO.READ']),
  page('review-experience', 'Campaigns and residents', 'marketing', '/reviews/experience', ['LEASING.READ']),
  page('review-capital', 'Capital and debt', 'finance', '/reviews/capital', ['FINANCE.READ']),
  page('review-close', 'Budget and close', 'meetings', '/reviews/close', ['PLAN.WORK']),
  page('review-people', 'Staffing', 'people', '/reviews/people', ['OPERATIONS.READ']),
  page('review-tax', 'Property tax', 'finance', '/reviews/tax', ['FINANCE.READ']),
  page('review-cash', 'Cash and reserves', 'finance', '/reviews/cash', ['FINANCE.READ']),
  page('review-deals', 'Acquisitions and disposals', 'finance', '/reviews/deals', ['DEALS.READ']),
  page('review-agreements', 'Management agreements', 'finance', '/reviews/agreements', ['PORTFOLIO.READ']),
  page('review-emergencies', 'Emergencies and continuity', 'governance', '/reviews/emergencies', ['RISK.READ']),
  page('review-energy', 'Energy and sustainability', 'facilities', '/reviews/energy', ['OPERATIONS.READ']),
  page('review-licences', 'Licences and rules', 'governance', '/reviews/licences', ['RISK.READ']),
  page('review-condition', 'Furniture, pests and water', 'facilities', '/reviews/condition', ['OPERATIONS.READ']),
  page('review-fees', 'Fees and price disclosure', 'finance', '/reviews/fees', ['PORTFOLIO.READ']),
  page('review-requests', 'Resident requests and response', 'facilities', '/reviews/requests', ['OPERATIONS.READ']),
  page('review-programmes', 'Community programmes', 'governance', '/reviews/programmes', ['PORTFOLIO.READ']),
  page('review-reputation', 'Reputation and public reviews', 'leasing', '/reviews/reputation', ['LEASING.READ']),
  page('review-conduct', 'Conduct and community standards', 'governance', '/reviews/conduct', ['CONDUCT.READ']),
  page('review-accommodations', 'Accommodation requests', 'governance', '/reviews/accommodations', ['ACCOMMODATION.READ']),
  page('review-network', 'Internet and building technology', 'facilities', '/reviews/network', ['OPERATIONS.READ']),
  page('review-access', 'Access, keys and site security', 'facilities', '/reviews/access', ['OPERATIONS.READ']),
  page('review-sharedservices', 'Head office and shared services', 'governance', '/reviews/sharedservices', ['OPERATIONS.READ']),
  page('review-controls', 'Controls and internal audit', 'governance', '/reviews/controls', ['CONTROLS.READ']),
  page('review-supplychain', 'Stores, turn materials and warranties', 'facilities', '/reviews/supplychain', ['OPERATIONS.READ']),
  page('review-opportunities', 'Opportunity board', 'finance', '/reviews/opportunities', ['PORTFOLIO.READ']),
  page('review-benchmarks', 'Benchmarks', 'portfolio', '/reviews/benchmarks', ['PORTFOLIO.READ']),
  page('review-campus', 'Campus intelligence', 'leasing', '/reviews/campus', ['PORTFOLIO.READ']),
  page('review-openings', 'Opening a new building', 'facilities', '/reviews/openings', ['PORTFOLIO.READ']),
  page('review-risk', 'Risk and insurance', 'governance', '/reviews/risk', ['RISK.READ']),
  page('noi-why', 'Why NOI moved', 'finance', '/finance/why', ['FINANCE.READ']),
  page('field-checks', 'Field checks', 'turns', '/work/field', ['OPERATIONS.READ']),
  page('planners', 'Planners', 'approvals', '/planners', ['OPERATIONS.READ']),
  page('process-time', 'Where time goes', 'overdue', '/process', ['OPERATIONS.READ']),
  page('value-record', 'Value record', 'finance', '/value', ['PORTFOLIO.READ']),
  page('predictions', 'Predictions', 'forecasts', '/predictions', ['PORTFOLIO.READ']),
  page('season', 'Season', 'forecasts', '/season', ['SEASON.PLAY']),
  page('automations', 'Automations', 'actions', '/work/automations', ['ACTIONS.WRITE']),
  page('automation-builder', 'Automation builder', 'actions', '/work/automations', ['AUTOMATION.MANAGE']),
  page('decision-requests', 'Decisions', 'approvals', '/work/decision-requests', ['PORTFOLIO.READ']),
  page('approvals', 'My approvals', 'approvals', '/work/approvals', ['PORTFOLIO.READ']),
  page('reports', 'Reports', 'reports', '/me/reports', ['REPORTS.EXPORT']),
  page('report-approvals', 'Report approvals', 'approvals', '/me/reports', ['REPORTS.APPROVE']),
  page('meetings', 'Meetings', 'meetings', '/me/meetings', ['PORTFOLIO.READ']),
  page('winston', 'Ask Winston', 'winston', '/me/winston', ['AI.USE', 'PORTFOLIO.READ']),
  page('data-health', 'Data health', 'data', '/me/data-health', ['ADMIN.DATA']),
  page('governance', 'Governance', 'governance', '/me/governance', ['ADMIN.DATA']),
  page('access', 'Access review', 'access', '/me/access', ['ADMIN.ACCESS']),
  page('glossary', 'Glossary', 'glossary', '/me/glossary'),
]

/** The one task that depends on the person's scope: offered only when there is exactly one property, so "my property" can mean only that one. */
export const MY_PROPERTY = 'my-property'

/** What each role starts with, in order. A code the person cannot use is left out. */
export const ROLE_TASKS: Readonly<Record<string, readonly string[]>> = {
  EXECUTIVE: ['exceptions', 'new-action', 'review-opportunities', 'review-deals', 'tool:compare', 'forecasts', 'season', 'meetings'],
  COO: ['exceptions', 'new-action', 'overdue-actions', 'review-opportunities', 'automation-builder', 'season', 'process-time', 'facilities'],
  FINANCE: ['finance', 'noi-why', 'review-assurance', 'review-cash', 'collections', 'tool:close-check', 'review-close', 'reports'],
  ASSET_MANAGER: ['asset', 'noi-why', 'review-deals', 'review-tax', 'tool:hold-sell', 'tool:dscr', 'planners', 'reports'],
  REGIONAL_MANAGER: ['exceptions', 'new-action', 'approvals', 'review-opportunities', 'review-requests', 'planners', 'tool:compare', 'forecasts'],
  PROPERTY_MANAGER: ['new-action', 'my-actions', MY_PROPERTY, 'review-requests', 'review-assignments', 'turns', 'field-checks', 'planners'],
  LEASING_MANAGER: ['review-leads', 'review-renewals', 'review-screening', 'tool:pace-target', 'performance', 'new-action', 'pricing', 'season'],
  ANALYST: ['datascope', 'review-benchmarks', 'review-opportunities', 'predictions', 'forecasts', 'tool:compare', 'reports', 'winston'],
  MARKETING: ['marketing', 'review-reputation', 'review-fees', 'review-campus', 'predictions', 'value-record', 'tool:channel-shift', 'reports'],
  FACILITIES: ['turns', 'maintenance', 'field-checks', 'planners', 'review-condition', 'review-supplychain', 'new-action', 'exceptions'],
  PROCUREMENT: ['procurement', 'review-supplychain', 'review-contracts', 'planners', 'tool:vendor-sheet', 'tool:reorder-point', 'process-time', 'reports'],
  DEVELOPMENT: ['development', 'review-openings', 'review-deals', 'tool:opening-slip', 'tool:gate-check', 'decision-requests', 'review-capital', 'tool:deadlines'],
  UNIVERSITY_PARTNERSHIP: ['partnerships', 'review-campus', 'review-openings', 'tool:deadlines', 'new-action', 'review-market', 'reports'],
  INVESTOR_REPORTING: ['investor', 'tool:capital', 'reports'],
  LEGAL_RISK: ['legal', 'review-licences', 'review-accommodations', 'review-conduct', 'review-controls', 'report-approvals', 'data-health', 'tool:deadlines'],
  DATA_ADMIN: ['data-health', 'season', 'automation-builder', 'access', 'governance', 'glossary'],
}

const FALLBACK_TASKS: readonly string[] = ['glossary', 'reports']

/** Starting value, untuned: enough to be useful, few enough to stay above the figures. */
export const MAX_TASKS = 8
export const TASKS_LAYOUT_CODE = 'TASKS'

export interface TaskSources {
  permissions: readonly string[]
  /** The drawer's tools, already filtered to what the person may use. */
  tools: readonly { code: string; title: string }[]
  views: readonly { savedViewId: string; viewName: string; moduleCode: string; filter: unknown }[]
  /** The properties in the person's scope (public ids). */
  properties: readonly string[]
}

/** Everything this person could pin. */
export function availableTasks({ permissions, tools, views, properties }: TaskSources): QuickTask[] {
  const holds = (needed: readonly string[]) => needed.every((p) => permissions.includes(p))
  const pages = PAGE_TASKS.filter((t) => holds(t.permissions)).map((t): QuickTask => ({ code: t.code, label: t.label, icon: t.icon, target: { kind: 'route', to: t.to, state: t.state } }))
  const mine: QuickTask[] = properties.length === 1 && holds(['PORTFOLIO.READ', 'LEASING.READ'])
    ? [{ code: MY_PROPERTY, label: 'My property', icon: 'property', target: { kind: 'route', to: `/performance/properties/${properties[0]}` } }]
    : []
  return [
    ...pages,
    ...mine,
    ...tools.map((t): QuickTask => ({ code: `tool:${t.code}`, label: t.title, icon: `tool:${t.code}`, target: { kind: 'tool', tool: t.code } })),
    ...views.map((v): QuickTask => ({ code: `view:${v.savedViewId}`, label: v.viewName, icon: 'view', target: { kind: 'view', moduleCode: v.moduleCode, filter: (v.filter ?? {}) as Record<string, string> } })),
  ]
}

/** The saved pins, or null when the person has not chosen any (so the role's list applies). An empty list is a choice. */
export function parsePins(raw: unknown): string[] | null {
  const pins = (raw as { pins?: unknown } | null | undefined)?.pins
  return Array.isArray(pins) ? [...new Set(pins.filter((c): c is string => typeof c === 'string'))] : null
}

export const pinsFor = (saved: string[] | null, role: string | null | undefined): readonly string[] => saved ?? (role ? ROLE_TASKS[role] : undefined) ?? FALLBACK_TASKS

/** The tasks to show, in pinned order. A pin the person cannot use now is not shown, and is kept so it returns with the access. */
export function shownTasks(pins: readonly string[], available: readonly QuickTask[]): QuickTask[] {
  const byCode = new Map(available.map((t) => [t.code, t]))
  return pins.flatMap((code) => byCode.get(code) ?? []).slice(0, MAX_TASKS)
}

/** Pins a task at the end, or unpins it. A full list takes no more. */
export function setPinned(pins: readonly string[], available: readonly QuickTask[], code: string, pinned: boolean): string[] {
  const without = pins.filter((c) => c !== code)
  if (!pinned) return without
  return pins.includes(code) || shownTasks(pins, available).length >= MAX_TASKS ? [...pins] : [...pins, code]
}

/** Moves a pin one shown place earlier or later, stepping over any that are not shown. The ends stay put. */
export function movePin(pins: readonly string[], available: readonly QuickTask[], code: string, delta: -1 | 1): string[] {
  const shown = shownTasks(pins, available).map((t) => t.code)
  const other = shown[shown.indexOf(code) + delta]
  if (!shown.includes(code) || !other) return [...pins]
  return pins.map((c) => (c === code ? other : c === other ? code : c))
}
