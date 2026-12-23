/**
 * Sample data for the About site's chart gallery: one example for every view the app can draw. All figures are made up, and nothing here comes from the API.
 * Percentages are fractions, as the server sends them. Property names are reused across charts on purpose, so the linked highlight has something to link.
 */
import type { ChartKind } from '../../../shared/widgets/logic/chart'

export interface SamplePoint {
  x: string | number; y: number; label?: string; target?: number; low?: number; high?: number
  size?: number; group?: string; q1?: number; q3?: number; outliers?: number[]; px?: number; py?: number; links?: { to: string; value?: number; related?: boolean }[]
}
export interface SampleSeries { seriesId: string; name: string; unit: string; points: SamplePoint[] }
export interface Sample { kind: ChartKind; title: string; use: string; series: SampleSeries[]; xAxisLabel?: string; yAxisLabel?: string }
export interface SampleGroup { id: string; title: string; lead: string; samples: Sample[] }

const series = (seriesId: string, name: string, unit: string, points: SamplePoint[]): SampleSeries => ({ seriesId, name, unit, points })
const of = (xs: readonly string[], ys: readonly number[]): SamplePoint[] => xs.map((x, i) => ({ x, y: ys[i]! }))

const MONTHS = ['2025-07', '2025-08', '2025-09', '2025-10', '2025-11', '2025-12', '2026-01', '2026-02', '2026-03', '2026-04', '2026-05', '2026-06', '2026-07', '2026-08', '2026-09', '2026-10', '2026-11', '2026-12']
const HALF = MONTHS.slice(-6)
const PROPERTIES = ['Harborstone', 'Maple Row', 'Foundry Lofts', 'Union Yard', 'Riverbend', 'Lakeside']
const DAY = 86_400_000
const day = (iso: string): number => Date.parse(`${iso}T00:00:00Z`) / DAY

const leasedTrend = [
  series('this', 'This term', 'PERCENT', of(MONTHS, [0.05, 0.07, 0.12, 0.19, 0.27, 0.33, 0.41, 0.52, 0.6, 0.66, 0.71, 0.75, 0.82, 0.9, 0.93, 0.93, 0.94, 0.95])),
  series('last', 'Last term', 'PERCENT', of(MONTHS, [0.04, 0.08, 0.14, 0.22, 0.31, 0.38, 0.47, 0.57, 0.64, 0.7, 0.76, 0.81, 0.87, 0.93, 0.95, 0.95, 0.96, 0.96])),
]

const revenue = [
  series('rent', 'Rent', 'CURRENCY', of(HALF, [1_240_000, 1_310_000, 1_580_000, 1_600_000, 1_590_000, 1_610_000])),
  series('fees', 'Fees', 'CURRENCY', of(HALF, [96_000, 210_000, 132_000, 88_000, 91_000, 84_000])),
  series('other', 'Other income', 'CURRENCY', of(HALF, [54_000, 61_000, 58_000, 66_000, 63_000, 70_000])),
]

const calls = Array.from({ length: 84 }, (_, i) => {
  const date = new Date((day('2026-09-07') + i) * DAY).toISOString().slice(0, 10)
  const weekend = i % 7 > 4
  const moveIn = i < 10 ? 14 - i : 0
  return { x: date, y: (weekend ? 2 : 6) + ((i * 7) % 5) + moveIn }
})

export const SAMPLE_GROUPS: readonly SampleGroup[] = [
  { id: 'time', title: 'Over time', lead: 'Zoom to the last six or twelve points, drag across a chart, or arrow through it from the keyboard.', samples: [
    { kind: 'LINE', title: 'Leasing pace against last term', use: 'Is this term ahead or behind at the same point?', series: leasedTrend },
    { kind: 'AREA', title: 'Physical occupancy', use: 'One measure and the shape of its year.', series: [series('occ', 'Occupancy', 'PERCENT', of(MONTHS, [0.52, 0.91, 0.94, 0.94, 0.93, 0.92, 0.93, 0.93, 0.92, 0.91, 0.78, 0.55, 0.5, 0.92, 0.95, 0.95, 0.94, 0.93]))] },
    { kind: 'BAR', title: 'Leases signed and cancelled', use: 'Two counts side by side, month by month.', series: [series('signed', 'Signed', 'COUNT', of(HALF, [412, 520, 188, 74, 96, 131])), series('cancelled', 'Cancelled', 'COUNT', of(HALF, [38, 51, 29, 11, 9, 14]))] },
    { kind: 'STACKED_BAR', title: 'Revenue by source', use: 'The total and what makes it up.', series: revenue },
    { kind: 'STACKED_AREA', title: 'Revenue mix', use: 'How the make-up shifts over the months.', series: revenue },
    { kind: 'MULTIPLES', title: 'Work orders by trade', use: 'Several trends, each on its own small chart.', series: [
      series('plumb', 'Plumbing', 'COUNT', of(HALF, [61, 104, 88, 70, 66, 59])), series('hvac', 'HVAC', 'COUNT', of(HALF, [95, 121, 74, 41, 48, 72])),
      series('elec', 'Electrical', 'COUNT', of(HALF, [33, 70, 52, 38, 35, 31])), series('appl', 'Appliances', 'COUNT', of(HALF, [28, 66, 41, 30, 27, 25])),
    ] },
    { kind: 'CALENDAR', title: 'Maintenance calls by day', use: 'Weekends and move-in week stand out at a glance.', series: [series('calls', 'Calls', 'COUNT', calls)] },
    { kind: 'CONTROL', title: 'Electricity use against the expected band', use: 'Which months are outside what weather and history suggest?', series: [series('kwh', 'kWh', 'COUNT', [
      ['Jul', 182_000, 168_000, 196_000], ['Aug', 201_000, 176_000, 208_000], ['Sep', 236_000, 172_000, 204_000], ['Oct', 214_000, 150_000, 180_000], ['Nov', 158_000, 140_000, 170_000], ['Dec', 166_000, 150_000, 182_000],
    ].map(([x, y, low, high]) => ({ x: String(x), y: Number(y), low: Number(low), high: Number(high) })))] },
  ] },
  { id: 'compare', title: 'Comparing properties', lead: 'Point at a property in one chart and it lights up in the others. Click to keep it lit.', samples: [
    { kind: 'HBAR', title: 'Open work orders by property', use: 'A ranking that reads on a phone. Switch it to Pareto, treemap or columns.', series: [series('open', 'Open work orders', 'COUNT', of(PROPERTIES, [18, 27, 22, 31, 64, 25]))] },
    { kind: 'BULLET', title: 'Leased occupancy against target', use: 'How far each property is from where it should be.', series: [series('leased', 'Leased', 'PERCENT', [0.96, 0.89, 0.78, 0.95, 0.86, 0.92].map((y, i) => ({ x: PROPERTIES[i]!, y, target: [0.95, 0.94, 0.93, 0.95, 0.93, 0.94][i]! })))] },
    { kind: 'SLOPE', title: 'Renewal rate, last year to this', use: 'Who improved and who slipped.', series: [series('before', 'Last year', 'PERCENT', of(PROPERTIES, [0.44, 0.51, 0.39, 0.48, 0.46, 0.55])), series('after', 'This year', 'PERCENT', of(PROPERTIES, [0.56, 0.49, 0.41, 0.52, 0.37, 0.54]))] },
    { kind: 'HEATMAP', title: 'Turn days by property and month', use: 'Each row on its own scale, so the odd month shows.', series: [
      series('hs', 'Harborstone', 'DAYS', of(['May', 'Jun', 'Jul', 'Aug'], [4.1, 4.3, 5.0, 4.6])), series('rb', 'Riverbend', 'DAYS', of(['May', 'Jun', 'Jul', 'Aug'], [5.2, 6.8, 8.9, 9.4])), series('ls', 'Lakeside', 'DAYS', of(['May', 'Jun', 'Jul', 'Aug'], [4.7, 4.9, 5.8, 5.1])),
    ] },
    { kind: 'RADAR', title: 'Resident survey profile', use: 'The shape of two properties across the same questions.', series: [
      series('hs', 'Harborstone', 'COUNT', of(['Maintenance', 'Staff', 'Cleanliness', 'Value', 'Safety'], [82, 88, 79, 71, 85])), series('rb', 'Riverbend', 'COUNT', of(['Maintenance', 'Staff', 'Cleanliness', 'Value', 'Safety'], [54, 76, 62, 68, 74])),
    ] },
    { kind: 'SCATTER', title: 'Rent against signing speed', use: 'Where price and pace disagree.', xAxisLabel: 'Monthly rent per bed', yAxisLabel: 'Leases a week', series: [series('plans', 'Leases a week', 'COUNT', [
      [720, 14], [760, 12], [795, 13], [840, 9], [880, 10], [905, 4], [960, 6], [1010, 5],
    ].map(([x, y], i) => ({ x: x!, y: y!, label: `Floor plan ${i + 1}` })))] },
    { kind: 'RANGE', title: 'Surveyed rents by unit type', use: 'Lowest, middle and highest around each campus.', series: [series('rent', 'Rent', 'CURRENCY', [
      { x: 'Studio', y: 1080, low: 940, high: 1290 }, { x: 'One bedroom', y: 1190, low: 1020, high: 1420 }, { x: 'Two bedroom', y: 910, low: 790, high: 1080 }, { x: 'Four bedroom', y: 760, low: 640, high: 890 },
    ])] },
    { kind: 'GRID', title: 'Move-out reasons by property', use: 'One shared scale, so any two cells compare.', series: [
      series('hs', 'Harborstone', 'COUNT', of(['Price', 'Location', 'Graduated', 'Service'], [14, 6, 52, 3])), series('mr', 'Maple Row', 'COUNT', of(['Price', 'Location', 'Graduated', 'Service'], [38, 11, 41, 7])), series('rb', 'Riverbend', 'COUNT', of(['Price', 'Location', 'Graduated', 'Service'], [17, 9, 44, 33])),
    ] },
  ] },
  { id: 'parts', title: 'Parts, flows and bridges', lead: 'What makes up a total, where things go and how one number became another.', samples: [
    { kind: 'DONUT', title: 'Receivables by age', use: 'A few parts of one whole.', series: [series('aging', 'Balance', 'CURRENCY', of(['Current', '1 to 30 days', '31 to 60 days', 'Over 60 days'], [186_000, 74_000, 31_000, 22_000]))] },
    { kind: 'TREEMAP', title: 'Operating expense by category', use: 'Many parts, sized by what they cost.', series: [series('exp', 'Expense', 'CURRENCY', of(['Payroll', 'Utilities', 'Repairs', 'Contracts', 'Marketing', 'Insurance', 'Admin'], [412_000, 268_000, 151_000, 133_000, 74_000, 66_000, 41_000]))] },
    { kind: 'PARETO', title: 'Repeat failures by cause', use: 'The few causes behind most of the work.', series: [series('fails', 'Failures', 'COUNT', of(['Drain blockage', 'Thermostat', 'Door lock', 'Water heater', 'Dishwasher', 'Lighting', 'Other'], [64, 47, 29, 18, 11, 7, 6]))] },
    { kind: 'FUNNEL', title: 'Leasing funnel', use: 'How many reach each stage, and the share that carries on.', series: [series('stage', 'Prospects', 'COUNT', of(['Enquiry', 'Tour', 'Application', 'Approved', 'Signed'], [2400, 1260, 780, 610, 520]))] },
    { kind: 'SANKEY', title: 'Where each channel’s leads end up', use: 'Follow the flow from source to outcome.', series: [
      series('leased', 'Leased', 'COUNT', of(['Website', 'Referral', 'Social', 'Walk-in'], [210, 140, 55, 90])), series('open', 'Still open', 'COUNT', of(['Website', 'Referral', 'Social', 'Walk-in'], [180, 60, 130, 25])), series('lost', 'Lost', 'COUNT', of(['Website', 'Referral', 'Social', 'Walk-in'], [320, 75, 410, 40])),
    ] },
    { kind: 'WATERFALL', title: 'NOI, budget to actual', use: 'Which lines closed or opened the gap.', series: [series('noi', 'NOI', 'CURRENCY', [
      { x: 'Budget', y: 940_000, low: 0, high: 940_000 }, { x: 'Rent', y: 38_000, low: 940_000, high: 978_000 }, { x: 'Concessions', y: -21_000, low: 957_000, high: 978_000 },
      { x: 'Utilities', y: -44_000, low: 913_000, high: 957_000 }, { x: 'Repairs', y: -19_000, low: 894_000, high: 913_000 }, { x: 'Payroll', y: 12_000, low: 894_000, high: 906_000 }, { x: 'Actual', y: 906_000, low: 0, high: 906_000 },
    ])] },
  ] },
  { id: 'plans', title: 'Plans, states and places', lead: 'Dates, readiness and the building itself. Marks and words carry the meaning, not colour alone.', samples: [
    { kind: 'TIMELINE', title: 'Capital project schedule', use: 'What overlaps, and what runs into move-in.', series: [series('plan', 'Schedule', 'DAYS', [
      ['Roof replacement', '2027-03-01', '2027-05-14'], ['Lift modernisation', '2027-04-05', '2027-07-30'], ['Unit refresh', '2027-05-17', '2027-08-06'], ['Parking resurfacing', '2027-06-07', '2027-06-25'],
    ].map(([x, from, to]) => ({ x: x!, y: day(to!) - day(from!), low: day(from!), high: day(to!) })))] },
    { kind: 'STATUS', title: 'Compliance by property', use: 'Problems and items to watch, found at once.', series: [
      series('hs', 'Harborstone', 'COUNT', of(['Fire', 'Lift', 'Boiler', 'Pool'], [2, 2, 2, 3])), series('rb', 'Riverbend', 'COUNT', of(['Fire', 'Lift', 'Boiler', 'Pool'], [0, 1, 2, 2])), series('ls', 'Lakeside', 'COUNT', of(['Fire', 'Lift', 'Boiler', 'Pool'], [2, 2, 1, 3])),
    ] },
    { kind: 'STACK', title: 'Turn readiness, floor by floor', use: 'Which units will be ready.', series: [3, 2, 1].map((floor) => series(`f${floor}`, `Floor ${floor}`, 'COUNT',
      [1, 2, 3, 4, 5, 6, 7, 8].map((unit) => ({ x: `${floor}0${unit}`, y: (unit * floor) % 7 === 0 ? 0 : (unit + floor) % 5 === 0 ? 1 : 2 })))) },
  ] },
  { id: 'spread', title: 'How values spread', lead: 'Cohorts, quartiles, bins, pairs and ranks. The figures come ready from the server.', samples: [
    { kind: 'SURVIVAL', title: 'Signed leases still in place', use: 'How much of a starting group is left, week by week.', series: [
      series('this', 'This year', 'PERCENT', of(['Week 0', 'Week 4', 'Week 8', 'Week 12', 'Week 16', 'Week 20'], [1, 0.97, 0.95, 0.91, 0.9, 0.87])),
      series('last', 'Last year', 'PERCENT', of(['Week 0', 'Week 4', 'Week 8', 'Week 12', 'Week 16', 'Week 20'], [1, 0.99, 0.98, 0.96, 0.95, 0.94])),
    ] },
    { kind: 'BOXPLOT', title: 'Days to clear an application', use: 'The middle, the middle half and the odd ones out.', series: [series('days', 'Days', 'DAYS', [
      { x: 'Harborstone', y: 3, low: 1, q1: 2, q3: 5, high: 8, size: 64, outliers: [13] }, { x: 'Maple Row', y: 4, low: 1, q1: 3, q3: 6, high: 10, size: 51 }, { x: 'Foundry Lofts', y: 9, low: 3, q1: 6, q3: 12, high: 18, size: 47, outliers: [24, 27] },
    ])] },
    { kind: 'HISTOGRAM', title: 'Days from move-out to deposit return', use: 'Where most fall, and the tail.', series: [series('n', 'Deposits', 'COUNT', of(['0 to 5', '5 to 10', '10 to 15', '15 to 20', '20 to 25', '25 to 30'], [41, 88, 132, 74, 29, 12]))] },
    { kind: 'DUMBBELL', title: 'Asking rent against comparables', use: 'Two values a row and the gap between them.', series: [series('ours', 'Ours', 'CURRENCY', of(PROPERTIES.slice(0, 4), [965, 880, 790, 1040])), series('comp', 'Comparables', 'CURRENCY', of(PROPERTIES.slice(0, 4), [940, 915, 850, 1010]))] },
    { kind: 'DIVERGING', title: 'NOI against budget', use: 'Who is over and who is under.', series: [series('var', 'NOI variance', 'CURRENCY', of(PROPERTIES, [42_000, -18_000, -64_000, 12_000, -37_000, 8_000]))] },
    { kind: 'BUMP', title: 'Pre-leasing rank by month', use: 'Who climbed and who fell.', series: PROPERTIES.slice(0, 5).map((p, i) => series(`p${i}`, p, 'COUNT', of(HALF, [[1, 1, 2, 1, 1, 1], [2, 3, 3, 4, 4, 5], [3, 2, 1, 2, 2, 2], [4, 4, 5, 3, 3, 3], [5, 5, 4, 5, 5, 4]][i]!))) },
    { kind: 'TORNADO', title: 'What moves the value of an appeal', use: 'Which assumption matters most, one changed at a time.', series: [
      series('low', 'Low case', 'CURRENCY', ['Assessed value', 'Win rate', 'Fee', 'Time to decide'].map((x, i) => ({ x, y: [21_000, 30_000, 52_000, 44_000][i]!, target: 48_000 }))),
      series('high', 'High case', 'CURRENCY', ['Assessed value', 'Win rate', 'Fee', 'Time to decide'].map((x, i) => ({ x, y: [83_000, 66_000, 45_000, 50_000][i]!, target: 48_000 }))),
    ] },
    { kind: 'STRIP', title: 'Insurance cost per bed', use: 'Every property on one line.', series: [series('ins', 'Cost per bed', 'CURRENCY', PROPERTIES.map((x, i) => ({ x, y: [410, 455, 610, 388, 720, 430][i]!, group: i === 2 ? 'SELECTED' : undefined })))] },
  ] },
  { id: 'mix', title: 'Size, mix and timing', lead: 'How big, made of what, and when it happens.', samples: [
    { kind: 'MARIMEKKO', title: 'Add-on revenue by property and kind', use: 'Width is the size of the property; height is its mix.', series: [
      series('park', 'Parking', 'CURRENCY', of(PROPERTIES.slice(0, 4), [62_000, 18_000, 9_000, 41_000])), series('pet', 'Pets', 'CURRENCY', of(PROPERTIES.slice(0, 4), [14_000, 11_000, 7_000, 9_000])), series('furn', 'Furniture', 'CURRENCY', of(PROPERTIES.slice(0, 4), [30_000, 22_000, 16_000, 12_000])),
    ] },
    { kind: 'BUBBLE', title: 'Price per bed against cap rate', use: 'Two measures, with beds as the area.', series: [series('deals', 'Cap rate', 'PERCENT', [[118_000, 0.061, 420, 'A'], [96_000, 0.068, 610, 'B'], [141_000, 0.052, 280, 'C'], [105_000, 0.064, 790, 'D']].map(([x, y, size, label]) => ({ x: Number(x), y: Number(y), size: Number(size), label: String(label) })))] },
    { kind: 'PUNCHCARD', title: 'When enquiries arrive', use: 'Weekday against hour.', series: ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'].map((d, i) => series(d, d, 'COUNT', [8, 10, 12, 14, 16, 18, 20, 22].map((h, k) => ({ x: h, y: ((i + 2) * (k + 3) * 7) % 23 + (k > 4 ? 9 : 0) })))) },
    { kind: 'WAFFLE', title: 'Leases checked against charges', use: 'A share out of a hundred squares.', series: [series('checked', 'Leases', 'COUNT', [{ x: 'Clean', y: 2_310 }, { x: 'Difference open', y: 140 }, { x: 'Not yet checked', y: 310 }])] },
    { kind: 'HORIZON', title: 'Network speed, every building', use: 'Many series in little height.', series: Array.from({ length: 8 }, (_, i) => series(`b${i}`, `Building ${i + 1}`, 'COUNT', Array.from({ length: 24 }, (__, k) => ({ x: k, y: 120 + ((k * (i + 3) * 13) % 190) })))) },
    { kind: 'UPTIME', title: 'Entry doors, day by day', use: 'Which days a thing was out.', series: ['North door', 'South door', 'Garage camera'].map((n, i) => series(`d${i}`, n, 'COUNT', Array.from({ length: 45 }, (_, k) => ({ x: new Date((day('2026-10-01') + k) * DAY).toISOString().slice(0, 10), y: (k * (i + 2)) % 29 === 7 ? 0 : (k + i) % 17 === 3 ? 1 : 2 })))) },
  ] },
  { id: 'places', title: 'Places, plans and paths', lead: 'Where things are, what waits for what and who is booked when.', samples: [
    { kind: 'SITEPLAN', title: 'Faults across a site', use: 'Position and state on a schematic.', series: [series('site', 'State', 'COUNT', [['Building A', 14, 22, 2], ['Building B', 46, 30, 0], ['Building C', 80, 18, 2], ['Clubhouse', 34, 72, 1], ['Garage', 74, 76, 2]].map(([x, px, py, y]) => ({ x: String(x), px: Number(px), py: Number(py), y: Number(y) })))] },
    { kind: 'ROOMBOARD', title: 'Beds by floor and unit', use: 'Every bed in a building.', series: [2, 1].map((floor) => series(`f${floor}`, `Floor ${floor}`, 'COUNT', [1, 2, 3].flatMap((u) => ['A', 'B', 'C', 'D'].map((bed, k) => ({ x: `${floor}0${u}${bed}`, label: bed, group: `${floor}0${u}`, y: (u * floor + k) % 7 === 0 ? 0 : (u + k) % 5 === 0 ? 1 : 2 }))))) },
    { kind: 'CRITICALPATH', title: 'What the opening date depends on', use: 'The chain that sets the end date.', series: [series('plan', 'Days', 'COUNT', [
      { x: 'shell', label: 'Shell complete', y: 2, low: day('2027-03-01'), high: day('2027-04-10'), group: 'CRITICAL' },
      { x: 'fire', label: 'Fire certificate', y: 1, low: day('2027-04-10'), high: day('2027-06-01'), group: 'CRITICAL', links: [{ to: 'shell' }] },
      { x: 'furn', label: 'Furniture delivered', y: 0, low: day('2027-05-01'), high: day('2027-07-20'), group: 'CRITICAL', links: [{ to: 'shell' }] },
      { x: 'net', label: 'Network live', y: 2, low: day('2027-05-10'), high: day('2027-06-15'), links: [{ to: 'shell' }] },
      { x: 'open', label: 'Residents move in', y: 1, low: day('2027-07-20'), high: day('2027-08-15'), group: 'CRITICAL', links: [{ to: 'fire' }, { to: 'furn' }, { to: 'net' }] },
    ])] },
    { kind: 'PROCESSMAP', title: 'The path a deposit return took', use: 'Where work went, how often and how long it sat.', series: [series('steps', 'Deposits', 'COUNT', [
      { x: 'out', label: 'Moved out', y: 376, size: 2, links: [{ to: 'check', value: 376 }] },
      { x: 'check', label: 'Inspected', y: 402, size: 5, links: [{ to: 'draft', value: 376 }] },
      { x: 'draft', label: 'Drafted', y: 402, size: 3, links: [{ to: 'approve', value: 402 }] },
      { x: 'approve', label: 'Approved', y: 402, size: 4, links: [{ to: 'check', value: 26 }, { to: 'refund', value: 376 }] },
      { x: 'refund', label: 'Refunded', y: 376, size: 1 },
    ])] },
    { kind: 'METRICTREE', title: 'What makes up net operating income', use: 'A figure broken into its parts.', series: [series('noi', 'NOI', 'CURRENCY', [
      { x: 'noi', label: 'Net operating income', y: 1_180_000, links: [{ to: 'rev' }, { to: 'exp' }] },
      { x: 'rev', label: 'Revenue', y: 1_760_000, links: [{ to: 'rent' }, { to: 'other' }, { to: 'occ', related: true }] },
      { x: 'rent', label: 'Rent', y: 1_610_000 }, { x: 'other', label: 'Fees and other', y: 150_000 }, { x: 'occ', label: 'Occupied beds', y: 2_140 },
      { x: 'exp', label: 'Operating expense', y: 580_000 },
    ])] },
    { kind: 'SCHEDULEBOARD', title: 'Technicians today', use: 'Who is booked when.', series: [
      series('t1', 'Crew one', 'HOURS', [{ x: 'a', label: 'Unit 204', y: 2, low: 8, high: 10.5 }, { x: 'b', label: 'Boiler check', y: 1, low: 11, high: 13 }, { x: 'c', label: 'Unit 311', y: 2, low: 14, high: 16 }]),
      series('t2', 'Crew two', 'HOURS', [{ x: 'd', label: 'Roof drain', y: 0, low: 9, high: 12 }, { x: 'e', label: 'Turn: 110', y: 2, low: 13, high: 17 }]),
    ] },
  ] },
  { id: 'depth', title: 'Pictures with depth', lead: 'Heights are measured from zero on flat front faces, so equal figures look equal. Choose a shape for its details, or press Flat view.', samples: [
    { kind: 'SKYLINE', title: 'Occupancy, tower by tower', use: 'Which properties stand taller, by region.', series: [series('occ', 'Occupancy', 'PERCENT', PROPERTIES.map((x, i) => ({ x, y: [0.95, 0.91, 0.88, 0.72, 0.93, 0.84][i]!, group: i < 3 ? 'North' : 'South' })))] },
    { kind: 'BUILDING', title: 'Units ready for move-in', use: 'Where the units still to do are.', series: ['Floor 1', 'Floor 2'].map((n, f) => series(`f${f}`, n, 'COUNT', Array.from({ length: 6 }, (_, i) => ({ x: `${f + 1}0${i + 1}`, y: [2, 2, 1, 2, 0, 2][(i + f) % 6]!, group: 'Building A' })))) },
    { kind: 'TERRAIN', title: 'Work ahead, week by duty', use: 'Which weeks are heavy.', series: ['Turns', 'Renewals', 'Close'].map((n, d) => series(`d${d}`, n, 'COUNT', of(['Week 1', 'Week 2', 'Week 3', 'Week 4'], [3 + d, 9 - d * 2, 5, 2 + d * 3]))) },
    { kind: 'RIVER', title: 'Month-end close', use: 'What holds up what.', series: [series('close', 'Close', 'COUNT', [
      { x: 'Post', y: 2, low: day('2026-12-01'), high: day('2026-12-08'), links: [{ to: 'Accrue' }] }, { x: 'Accrue', y: 2, low: day('2026-12-09'), high: day('2026-12-15'), links: [{ to: 'Review' }] },
      { x: 'Review', y: 0, low: day('2026-12-16'), high: day('2026-12-21'), links: [{ to: 'Pack' }] }, { x: 'Pack', y: 3, low: day('2026-12-23'), high: day('2026-12-30') },
    ])] },
    { kind: 'FLOWMAP', title: 'Notices waiting at each step', use: 'Where things queue.', series: [series('notices', 'Notices', 'COUNT', [
      { x: 'Draft', y: 3, links: [{ to: 'Review' }] }, { x: 'Review', y: 7, links: [{ to: 'Send' }, { to: 'Sent back' }] }, { x: 'Send', y: 1 }, { x: 'Sent back', y: 2 },
    ])] },
    { kind: 'STAIRS', title: 'Value recorded by quarter', use: 'Two bases, kept apart.', series: [series('est', 'Estimated', 'CURRENCY', of(['Q1', 'Q2', 'Q3', 'Q4'], [30_000, 45_000, 38_000, 60_000])), series('got', 'Measured', 'CURRENCY', of(['Q1', 'Q2', 'Q3', 'Q4'], [12_000, 20_000, 33_000, 41_000]))] },
    { kind: 'DAYTHEATRE', title: 'Tours by host', use: 'The shape of one day.', series: [
      series('sam', 'Sam', 'HOURS', [{ x: 'Ortiz visit', y: 2, low: 600, high: 645 }, { x: 'Lee visit', y: 1, low: 630, high: 675 }]),
      series('priya', 'Priya', 'HOURS', [{ x: 'Group tour', y: 2, low: 780, high: 840 }, { x: 'Video tour', y: 2, low: 900, high: 930 }]),
    ] },
    { kind: 'DIAL', title: 'Obligations round the year', use: 'When the year is busy.', series: [series('due', 'Due', 'COUNT', ['01-31', '03-15', '06-30', '09-15', '12-31'].map((d, i) => ({ x: `Item ${i + 1}`, y: 2, low: day(`2026-${d}`) })))] },
    { kind: 'GAUGE', title: 'Concession used against its cap', use: 'How close to the limit.', series: [series('cap', 'Used', 'CURRENCY', [{ x: 'Two bed', y: 92_000, target: 100_000 }, { x: 'Studio', y: 41_000, target: 90_000 }])] },
    { kind: 'SWIMLANES', title: 'Approvals by owner', use: 'Who has what, oldest first.', series: [
      series('me', 'Needs me', 'COUNT', [{ x: 'Vendor terms', y: 0, low: day('2026-12-20') }, { x: 'Spend request', y: 1, low: day('2026-12-28') }]),
      series('them', 'Waiting', 'COUNT', [{ x: 'Roof quote', y: 2, low: day('2026-12-15') }, { x: 'Lease wording', y: 2, low: day('2026-12-18') }]),
    ] },
  ] },
]

export const FAN_SAMPLE = {
  anchor: { label: 'Today', value: 0.61 },
  points: [
    { label: 'Jan', value: 0.68, low: 0.66, high: 0.7 }, { label: 'Mar', value: 0.79, low: 0.75, high: 0.82 }, { label: 'May', value: 0.86, low: 0.81, high: 0.9 }, { label: 'Aug', value: 0.93, low: 0.87, high: 0.97 },
  ],
}

export const SUNBURST_SAMPLE = ['Building A', 'Building B', 'Building C'].flatMap((group, i) =>
  ['Studio', 'Two bedroom', 'Four bedroom'].map((part, k) => ({ group, part, value: 24 + ((i + 1) * (k + 2) * 11) % 90 })))

export const MAP_SAMPLE: readonly { region: string; label: string; value: number }[] = [
  ['East', 'Harborstone', 0.96], ['East', 'Maple Row', 0.89], ['East', 'Foundry Lofts', 0.78], ['West', 'Union Yard', 0.95], ['West', 'Southbank', 0.71], ['West', 'Westfield', 0.84],
  ['Central', 'Riverbend', 0.86], ['Central', 'Summit', 0.93], ['South', 'Lakeside', 0.92], ['South', 'Pioneer Court', 0.88],
].map(([region, label, value]) => ({ region: String(region), label: String(label), value: Number(value) }))
