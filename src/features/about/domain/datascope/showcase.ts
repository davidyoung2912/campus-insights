/**
 * The worked examples and method pictures of the DataScope About pages. All figures are made up for these pages, and nothing here comes from the API. They are drawn with the
 * app's own chart component, so a visitor can switch views as they would in the product.
 */
import type { Sample, SamplePoint } from '../samples'

export interface Shown {
  id: string
  /** The button. */
  label: string
  /** The question as a person would ask it. */
  question: string
  /** What the picture shows: where, never why. */
  reading: string
  chart: Sample
  table?: { head: readonly string[]; rows: readonly (readonly string[])[] }
}

const series = (seriesId: string, name: string, unit: string, points: SamplePoint[]) => ({ seriesId, name, unit, points })
const of = (xs: readonly string[], ys: readonly number[]): SamplePoint[] => xs.map((x, i) => ({ x, y: ys[i]! }))
const chart = (kind: Sample['kind'], title: string, use: string, s: Sample['series'], xAxisLabel?: string, yAxisLabel?: string): Sample => ({ kind, title, use, series: s, xAxisLabel, yAxisLabel })

const PLACES = ['Harborstone', 'Maple Row', 'Foundry Lofts', 'Union Yard']
const TRADES = ['Plumbing', 'HVAC', 'Electrical', 'Appliances']
const HALF = ['2026-07', '2026-08', '2026-09', '2026-10', '2026-11', '2026-12']

const bridge = chart('WATERFALL', 'Operating expense, budget to actual', 'Which categories moved it.', [series('exp', 'Operating expense', 'CURRENCY', [
  { x: 'Budget', y: 1_200_000, low: 0, high: 1_200_000 }, { x: 'Utilities', y: 64_000, low: 1_200_000, high: 1_264_000 }, { x: 'Repairs', y: 21_000, low: 1_264_000, high: 1_285_000 },
  { x: 'Payroll', y: -9_000, low: 1_276_000, high: 1_285_000 }, { x: 'Contracts', y: 6_000, low: 1_276_000, high: 1_282_000 }, { x: 'Actual', y: 1_282_000, low: 0, high: 1_282_000 },
])])

const vendorTrade = chart('HEATMAP', 'Days to complete, vendor by trade', 'One cell stands out.', [
  series('a', 'Cedarline', 'DAYS', of(TRADES, [9.4, 3.1, 3.4, 2.9])), series('b', 'Northfield', 'DAYS', of(TRADES, [3.0, 3.3, 2.8, 3.1])), series('c', 'Bright Current', 'DAYS', of(TRADES, [3.2, 2.9, 3.0, 3.4])),
])

const funnel = chart('SANKEY', 'Where each channel’s prospects end up', 'Follow them to a lease or not.', [
  series('leased', 'Leased', 'COUNT', of(['Website', 'Referral', 'Listing site', 'Walk-in'], [190, 150, 60, 80])), series('open', 'Still open', 'COUNT', of(['Website', 'Referral', 'Listing site', 'Walk-in'], [160, 70, 140, 30])),
  series('lost', 'Lost', 'COUNT', of(['Website', 'Referral', 'Listing site', 'Walk-in'], [330, 80, 420, 50])),
])

const turns = chart('BOXPLOT', 'Days to turn a unit', 'The average hides the slow tail.', [series('days', 'Days', 'DAYS', [
  { x: 'Harborstone', y: 4, low: 2, q1: 3, q3: 6, high: 9, size: 118 }, { x: 'Maple Row', y: 5, low: 2, q1: 4, q3: 6, high: 10, size: 96 }, { x: 'Foundry Lofts', y: 5, low: 2, q1: 4, q3: 11, high: 19, size: 104, outliers: [26, 31] },
])])

export const DEMOS: Readonly<Record<string, Shown>> = {
  expense: {
    id: 'expense', label: 'Expense over budget', question: 'Why did operating expense differ from budget?', reading: 'Most of the gap sits in utilities, then repairs. Step into utilities to see the property and the month it starts.', chart: bridge,
    table: { head: ['Category', 'Actual', 'Budget', 'Change'], rows: [['Utilities', '$346,000', '$282,000', '+$64,000'], ['Repairs', '$171,000', '$150,000', '+$21,000'], ['Contracts', '$139,000', '$133,000', '+$6,000'], ['Payroll', '$626,000', '$635,000', '-$9,000']] },
  },
  vendor: {
    id: 'vendor', label: 'A slow vendor', question: 'Which vendor is slow, and on which trade?', reading: 'Cedarline is slow on plumbing and in line elsewhere. Neither the vendor nor the trade alone shows it.', chart: vendorTrade,
    table: { head: ['Vendor', ...TRADES], rows: [['Cedarline', '9.4', '3.1', '3.4', '2.9'], ['Northfield', '3.0', '3.3', '2.8', '3.1'], ['Bright Current', '3.2', '2.9', '3.0', '3.4']] },
  },
  funnel: { id: 'funnel', label: 'Sources to leases', question: 'Which lead sources turn into leases?', reading: 'Referrals carry on to a lease far more often than listing sites, which bring the most prospects who are lost.', chart: funnel },
  turns: { id: 'turns', label: 'Slow turns', question: 'Is the average hiding slow turns?', reading: 'Foundry Lofts has a typical turn like its neighbours and a much longer tail.', chart: turns },
  sources: { id: 'sources', label: 'Sources to leases', question: 'Which sources turn into leases?', reading: 'Referrals convert best; the listing site brings volume that mostly does not.', chart: funnel },
  spend: {
    id: 'spend', label: 'Cost of a lease', question: 'What does a lease cost by source?', reading: 'The listing site costs the most per lease in this made-up term.',
    chart: chart('HBAR', 'Cost per lease', 'By source.', [series('cpl', 'Cost per lease', 'CURRENCY', of(['Listing site', 'Social', 'Website', 'Walk-in', 'Referral'], [612, 488, 214, 96, 74]))]),
  },
  service: {
    id: 'service', label: 'What residents ask', question: 'What do residents ask about?', reading: 'Internet and package questions lead.',
    chart: chart('HBAR', 'Requests by topic', 'This term.', [series('req', 'Requests', 'COUNT', of(['Internet', 'Packages', 'Billing', 'Access', 'Noise'], [184, 131, 96, 58, 27]))]),
  },
  rooms: {
    id: 'rooms', label: 'Busy rooms', question: 'When are the rooms busy?', reading: 'Study rooms fill in the evening while the media room has space all day.',
    chart: chart('HEATMAP', 'Open slots booked', 'Room by time of day.', [
      series('s', 'Study room', 'PERCENT', of(['Morning', 'Afternoon', 'Evening'], [0.31, 0.62, 0.94])), series('f', 'Fitness', 'PERCENT', of(['Morning', 'Afternoon', 'Evening'], [0.71, 0.4, 0.83])), series('m', 'Media room', 'PERCENT', of(['Morning', 'Afternoon', 'Evening'], [0.08, 0.17, 0.36])),
    ]),
  },
  trades: {
    id: 'trades', label: 'Offers by trade', question: 'How do offers go, by trade?', reading: 'Electrical offers are declined most often.',
    chart: chart('BAR', 'Offered and accepted', 'By trade.', [series('o', 'Offered', 'COUNT', of(TRADES, [64, 48, 39, 22])), series('a', 'Accepted', 'COUNT', of(TRADES, [58, 41, 24, 20]))]),
  },
  declines: {
    id: 'declines', label: 'Why declined', question: 'Why are offers declined?', reading: 'No capacity in the window accounts for most declines.',
    chart: chart('DONUT', 'Declines by reason', 'This season.', [series('d', 'Declines', 'COUNT', of(['No capacity', 'Outside trade', 'Window too short', 'Other'], [19, 6, 5, 2]))]),
  },
  occupancy: {
    id: 'occupancy', label: 'Leased occupancy', question: 'How has leased occupancy moved?', reading: 'Up across the autumn, from approved packages only.',
    chart: chart('LINE', 'Leased occupancy', 'By month.', [series('occ', 'Leased occupancy', 'PERCENT', of(HALF, [0.88, 0.9, 0.94, 0.95, 0.95, 0.96]))]),
  },
  obligations: {
    id: 'obligations', label: 'Overdue obligations', question: 'Which agreement has overdue obligations?', reading: 'One agreement holds most of what is overdue.',
    chart: chart('STACKED_BAR', 'Obligations due', 'Complete and overdue by agreement.', [series('c', 'Complete', 'COUNT', of(['Housing agreement', 'Services agreement', 'Master lease'], [14, 9, 6])), series('o', 'Overdue', 'COUNT', of(['Housing agreement', 'Services agreement', 'Master lease'], [1, 4, 0]))]),
  },
}

/** One picture for each of the methods DataScope offers, in the order the method picker lists them. */
export const METHODS: readonly Shown[] = [
  { id: 'compare', label: 'Compare with peers', question: 'Which properties turn units slower than others of their type?', reading: 'Each property against the middle of its group.', chart: chart('DUMBBELL', 'Days to turn against peers', 'Gap to the median.', [series('p', 'Property', 'DAYS', of(PLACES, [4.2, 5.1, 9.3, 4.8])), series('m', 'Peer median', 'DAYS', of(PLACES, [5.0, 5.0, 5.0, 5.0]))]) },
  { id: 'trend', label: 'Trend', question: 'How is NOI moving against the year before?', reading: 'By month, quarter or year beside the year before.', chart: chart('LINE', 'NOI by month', 'Against the year before.', [series('t', 'This year', 'CURRENCY', of(HALF, [810_000, 905_000, 1_010_000, 990_000, 975_000, 998_000])), series('l', 'Year before', 'CURRENCY', of(HALF, [790_000, 870_000, 940_000, 955_000, 960_000, 962_000]))]) },
  { id: 'pace', label: 'Leasing pace', question: 'Is leasing on pace against last year and target?', reading: 'The leasing page’s own curve, against target and the year before.', chart: chart('LINE', 'Leased for the fall term', 'Share of beds.', [series('t', 'This year', 'PERCENT', of(HALF, [0.71, 0.8, 0.84, 0.87, 0.89, 0.9])), series('l', 'Year before', 'PERCENT', of(HALF, [0.68, 0.76, 0.83, 0.88, 0.91, 0.93]))]) },
  { id: 'bridge', label: 'Bridge', question: 'What moved operating expense against budget?', reading: 'The largest steps, the rest, and anything left over.', chart: bridge },
  { id: 'contribution', label: 'What makes it up', question: 'What makes up add-on revenue?', reading: 'Width is size; height is mix.', chart: chart('MARIMEKKO', 'Add-on revenue', 'By property and kind.', [series('k', 'Parking', 'CURRENCY', of(PLACES, [62_000, 18_000, 9_000, 41_000])), series('p', 'Pets', 'CURRENCY', of(PLACES, [14_000, 11_000, 7_000, 9_000])), series('f', 'Furniture', 'CURRENCY', of(PLACES, [30_000, 22_000, 16_000, 12_000]))]) },
  { id: 'funnel', label: 'Funnel and flow', question: 'Where do prospects drop away?', reading: 'Each prospect once, at the furthest stage reached.', chart: chart('FUNNEL', 'Leasing funnel', 'Share that carries on.', [series('s', 'Prospects', 'COUNT', of(['Enquiry', 'Tour', 'Application', 'Lease'], [1760, 940, 620, 480]))]) },
  { id: 'spread', label: 'Spread', question: 'Is the average hiding slow turns?', reading: 'The middle, the middle half and the odd ones out.', chart: turns },
  { id: 'together', label: 'Moving together', question: 'Do slow turns and missed ready dates go together?', reading: 'One point a property, with the link put in words. It is not a cause.', chart: chart('SCATTER', 'Days to turn and ready on time', 'By property.', [series('r', 'Ready on time', 'PERCENT', [[4.1, 0.96], [4.8, 0.93], [5.2, 0.92], [6.0, 0.88], [7.4, 0.81], [9.3, 0.72]].map(([x, y], i) => ({ x: x!, y: y!, label: 'Property ' + (i + 1) })))], 'Days to turn', 'Ready on time') },
  { id: 'cohorts', label: 'Cohorts', question: 'How quickly does each month of inquiries turn into leases?', reading: 'A cell stays blank until the whole cohort has had that long.', chart: chart('HEATMAP', 'Leased within so many months', 'By inquiry month.', [series('a', 'Aug', 'PERCENT', of(['1 month', '2 months', '3 months'], [0.11, 0.19, 0.26])), series('s', 'Sep', 'PERCENT', of(['1 month', '2 months', '3 months'], [0.09, 0.17, 0.23])), series('o', 'Oct', 'PERCENT', of(['1 month', '2 months'], [0.13, 0.22]))]) },
  { id: 'whatif', label: 'What if', question: 'What if pace slows and rents rise a little?', reading: 'Hypothetical, from the existing scenario calculation. Nothing is saved.', chart: chart('DIVERGING', 'Change in projected revenue', 'One input at a time.', [series('v', 'Change', 'CURRENCY', of(['Pace +5', 'Pace -5', 'Rent +3%', '50 beds offline'], [118_000, -126_000, 94_000, -212_000]))]) },
  { id: 'outlook', label: 'Outlook', question: 'Where is occupancy heading?', reading: 'A published forecast where one covers the same properties, else a labelled baseline.', chart: chart('AREA', 'Occupancy outlook', 'By month.', [series('o', 'Occupancy', 'PERCENT', of(['2027-01', '2027-02', '2027-03', '2027-04', '2027-05', '2027-06'], [0.93, 0.93, 0.92, 0.91, 0.79, 0.56]))]) },
]
