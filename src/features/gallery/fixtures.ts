/** Fixed sample payloads for the dev-only widget gallery and its tests. Every name and figure is fictional. */
import type { ActionSummary, ChartWidgetData, DashboardData, DataTableData, ExceptionSummary, KpiCardData, MetricValue } from '../../shared/api/types'

const metric = (o: Partial<MetricValue> & Pick<MetricValue, 'code' | 'label' | 'unit'>): MetricValue => ({ certificationStatus: 'CERTIFIED', definitionVersion: '1.0', ...o })

export const KPIS: KpiCardData[] = [
  { key: 'occ', title: 'Physical occupancy', metric: metric({ code: 'OCC-001', label: 'Physical occupancy', unit: 'PERCENT', value: 0.925, variance: 0.021, varianceUnit: 'PERCENT_POINTS', trend: 'UP', favorability: 'FAVORABLE', comparisonLabel: 'last year', numerator: 10175, denominator: 11000, freshness: { status: 'CURRENT', asOfUtc: '2026-12-06T06:00:00Z' } }), severity: 'NONE', route: '/performance' },
  { key: 'canc', title: 'Cancellation rate', metric: metric({ code: 'LEA-010', label: 'Cancellation rate', unit: 'PERCENT', value: 0.043, variance: 0.006, varianceUnit: 'PERCENT_POINTS', trend: 'UP', favorability: 'UNFAVORABLE', comparisonLabel: 'last year' }), subtitle: 'Fall 2027-28', severity: 'WARNING' },
  { key: 'pace', title: 'Leasing pace', metric: metric({ code: 'LEA-001', label: 'Leasing pace', unit: 'PERCENT', value: 0.71, trend: 'FLAT', favorability: 'NEUTRAL', certificationStatus: 'PROVISIONAL' }), severity: 'INFO' },
  { key: 'tour', title: 'Tour-to-lease', metric: metric({ code: 'LEA-007', label: 'Tour-to-lease', unit: 'PERCENT', certificationStatus: 'ILLUSTRATIVE' }), subtitle: 'No tours recorded for this selection' },
]

const weeks = ['W1', 'W2', 'W3', 'W4', 'W5', 'W6']
const series = (id: string, name: string, ys: (number | null)[], unit = 'PERCENT') => ({ seriesId: id, name, unit, points: ys.map((y, i) => ({ x: weeks[i], y: y as number, label: weeks[i] })) })

export const LINE: ChartWidgetData = { widgetType: 'LINE', title: 'Leasing pace by week', yAxisLabel: 'Share of beds', series: [series('cur', 'This year', [0.42, 0.5, null, 0.63, 0.68, 0.71]), series('prior', 'Last year', [0.4, 0.46, 0.52, 0.58, 0.61, 0.66])] }
export const AREA: ChartWidgetData = { widgetType: 'AREA', title: 'Occupied beds', series: [series('occ', 'Occupied', [9800, 9900, 10020, 10100, 10175, 10200], 'BEDS')] }
export const BAR: ChartWidgetData = { widgetType: 'BAR', title: 'Beds by region', series: [{ seriesId: 'b', name: 'Beds', unit: 'BEDS', points: [{ x: 'North', y: 3100 }, { x: 'South', y: 2800 }, { x: 'East', y: null as unknown as number }, { x: 'West', y: 2400 }] }] }
export const STACKED: ChartWidgetData = { widgetType: 'STACKED_BAR', title: 'Lease status by month', series: [series('s', 'Signed', [200, 260, 310, 350, 380, 400], 'COUNT'), series('p', 'Pending', [90, 80, 70, 60, 40, 30], 'COUNT')] }
export const FUNNEL: ChartWidgetData = { widgetType: 'FUNNEL', title: 'Leasing funnel', series: [{ seriesId: 'f', name: 'Prospects', unit: 'COUNT', points: [{ x: 'Leads', y: 1200 }, { x: 'Tours', y: 540 }, { x: 'Applications', y: 310 }, { x: 'Leases', y: 240 }] }] }
export const EMPTY_CHART: ChartWidgetData = { widgetType: 'LINE', title: 'No data yet', series: [series('n', 'None', [null, null])], emptyMessage: 'No weeks have been recorded for this term yet.' }

export const TABLE: DataTableData = {
  widgetType: 'TABLE', title: 'Properties', totalRows: 16, route: '/performance',
  columns: [
    { key: 'name', label: 'Property', dataType: 'TEXT', sortable: true },
    { key: 'occ', label: 'Occupancy', dataType: 'PERCENT', sortable: true },
    { key: 'beds', label: 'Beds', dataType: 'NUMBER', sortable: true },
    { key: 'rev', label: 'Revenue', dataType: 'CURRENCY', sortable: true },
  ],
  rows: [
    { name: 'Birchwood Commons', occ: 0.94, beds: 640, rev: 812000 },
    { name: 'Aspen Court', occ: null, beds: 410, rev: null },
    { name: 'Cedar Row', occ: 0.88, beds: 520, rev: 640500 },
  ],
}

export const RANKING = [
  { label: 'Birchwood Commons', value: 0.94, unit: 'PERCENT', note: 'North' },
  { label: 'Cedar Row', value: 0.88, unit: 'PERCENT', note: 'South' },
  { label: 'Aspen Court', value: null, unit: 'PERCENT', note: 'East' },
]

export const EXCEPTIONS: ExceptionSummary[] = [
  { exceptionId: '00000000-0000-4000-8000-000000000001', severityCode: 'CRITICAL', statusCode: 'OPEN', title: 'Occupancy 6 points behind last year', propertyName: 'Cedar Row', detectedAtUtc: '2026-12-05T10:00:00Z', estimatedExposure: 125000 },
  { exceptionId: '00000000-0000-4000-8000-000000000002', severityCode: 'MEDIUM', statusCode: 'IN_PROGRESS', title: 'Cancellations rising', propertyName: 'Aspen Court' },
]
export const ACTIONS: ActionSummary[] = [
  { actionId: '00000000-0000-4000-8000-000000000011', title: 'Review pricing on two-bedroom units', priorityCode: 'HIGH', statusCode: 'OPEN', dueDate: '2026-12-10', assignedToName: 'Demo Manager', propertyName: 'Cedar Row', isOverdue: true },
  { actionId: '00000000-0000-4000-8000-000000000012', title: 'Confirm tour schedule', priorityCode: 'LOW', statusCode: 'IN_PROGRESS', dueDate: '2026-12-18' },
]

export const DASHBOARD: DashboardData = {
  dashboardCode: 'GALLERY', personaCode: 'DEMO', title: 'Gallery', context: {} as DashboardData['context'], kpis: KPIS,
  widgets: [
    { key: 'trend', widgetType: 'LINE', title: 'Pace', priority: 2, chart: LINE },
    { key: 'kpis', widgetType: 'KPI_STRIP', title: 'Key figures', priority: 1, kpis: KPIS },
    { key: 'table', widgetType: 'TABLE', title: 'Properties', priority: 3, table: TABLE },
    { key: 'none', widgetType: 'RANKING', title: 'Nothing ranked', priority: 4, items: [] },
    { key: 'future', widgetType: 'HOLOGRAM', title: 'Unknown type is not drawn', priority: 0 } as unknown as DashboardData['widgets'][number],
  ],
}
