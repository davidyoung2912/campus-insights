import type { SectionPlan } from './sectionModel'

/**
 * How each long dashboard page is grouped, by dashboard code. The grouping follows the questions a reader brings to the page, in the order they ask them: where do we stand (summary),
 * then the main subject, then the detail, then what-ifs. A key names a widget the server sends; the first section called "overview" also takes any headline strip, briefing or basis
 * line. `src/gates/sections.test.ts` checks every key against the server's builders. A section with no keys is filled by a block the screen passes in under the same id.
 */
const SUMMARY = { id: 'overview', title: 'Summary', icon: 'overview' } as const
const SCENARIOS: SectionPlan = { id: 'scenarios', title: 'Scenarios to try', icon: 'scenarios', keys: [] }

export const SECTION_PLANS: Readonly<Record<string, readonly SectionPlan[]>> = {
  LEASING: [
    { ...SUMMARY, keys: ['leasing-kpis', 'inventory'] },
    { id: 'pace', title: 'Leasing pace', icon: 'pace', keys: ['pace-curve', 'signings-by-plan', 'signings-by-month', 'pace-ranking', 'pace-rank', 'pace-last-year'] },
    { id: 'funnel', title: 'Funnel and applications', icon: 'funnel', keys: ['funnel', 'conversion-lead', 'conversion-lease', 'stage-aging', 'stage-spread'] },
    { id: 'occupancy', title: 'Occupancy', icon: 'occupancy', keys: ['occupancy-trend'] },
    { id: 'renewals', title: 'Renewals and rent', icon: 'renewals', keys: [] },
    SCENARIOS,
  ],
  REGIONAL: [
    { ...SUMMARY, keys: ['regional-kpis'] },
    { id: 'compare', title: 'Property comparison', icon: 'compare', keys: ['pace-ranking', 'property-comparison', 'pace-by-property', 'pace-occupancy-scatter'] },
    { id: 'occupancy', title: 'Occupancy', icon: 'occupancy', keys: ['occupancy-trend', 'vacancy-horizon'] },
    { id: 'renewals', title: 'Renewals and rent', icon: 'renewals', keys: ['renewal-map'] },
    SCENARIOS,
  ],
  PROPERTY: [
    { ...SUMMARY, keys: ['property-kpis'] },
    { id: 'pace', title: 'Leasing pace and funnel', icon: 'pace', keys: ['pace-curve', 'funnel'] },
    { id: 'occupancy', title: 'Occupancy and beds', icon: 'occupancy', keys: ['occupancy-trend', 'inventory'] },
  ],
  FINANCE: [
    { ...SUMMARY, keys: ['finance-kpis', 'finance-basis', 'finance-trend', 'finance-revenue-month'] },
    { id: 'variance', title: 'Variance and profit and loss', icon: 'variance', keys: ['noi-bridge', 'finance-pnl'] },
    { id: 'properties', title: 'Properties and accounts', icon: 'properties', keys: ['property-noi-ranking', 'finance-noi-vs-budget', 'finance-margin-strip', 'finance-margin-map', 'finance-revenue-mix', 'property-noi', 'account-detail', 'finance-expense-map'] },
    { id: 'receivables', title: 'Receivables and cash', icon: 'receivables', keys: ['finance-cash', 'receivables-aging'] },
    { id: 'forecast', title: 'Forecast quality', icon: 'forecast', keys: [] },
    SCENARIOS,
  ],
  ASSET: [
    { ...SUMMARY, keys: ['asset-kpis', 'asset-basis', 'asset-trend'] },
    { id: 'watchlist', title: 'Watchlist', icon: 'watchlist', keys: ['asset-watchlist'], badge: { key: 'asset-watchlist', noun: 'flagged', attention: true } },
    { id: 'investment', title: 'Investment and returns', icon: 'investment', keys: ['asset-investment-kpis', 'asset-investment', 'asset-capital-returns', 'asset-value-change', 'asset-yield-growth', 'asset-plan-progress'] },
    SCENARIOS,
  ],
  FACILITIES: [
    { ...SUMMARY, keys: ['facilities-kpis', 'facilities-basis'] },
    { id: 'backlog', title: 'Work-order backlog', icon: 'backlog', keys: ['backlog-by-age', 'backlog-age-heat', 'priority-sla', 'work-days-spread', 'vendor-days-range', 'work-opened-heat'] },
    { id: 'properties', title: 'By property', icon: 'properties', keys: ['properties-by-backlog', 'crew-rework-heat', 'property-facilities', 'turn-days-spread'] },
    SCENARIOS,
  ],
  MARKETING: [
    { ...SUMMARY, keys: ['marketing-kpis', 'marketing-basis'] },
    { id: 'channels', title: 'Channels', icon: 'channels', keys: ['channels-by-cost', 'channel-spend-chart', 'channel-flow', 'channel-funnel', 'channel-scatter', 'campaign-river', 'marketing-channels'] },
    SCENARIOS,
  ],
  PROCUREMENT: [
    { ...SUMMARY, keys: ['procurement-kpis', 'procurement-basis'] },
    { id: 'vendors', title: 'Vendors', icon: 'vendors', keys: ['vendor-spend-chart', 'vendor-scatter', 'vendor-spend'] },
    { id: 'expenses', title: 'Property expenses', icon: 'expenses', keys: ['property-expenses'] },
    SCENARIOS,
  ],
}
