/** Made-up sample values for the picture gallery (development only) and the About site's Charts examples. Nothing here comes from the API. */
import { DEPTH_KINDS, PICTURE_KINDS, type Mark, type PictureData, type PictureKind } from './model'

const TODAY = '2026-12-22'
const m = (id: string, label: string, more: Partial<Mark> = {}): Mark => ({ id, label, ...more })

const stages = [
  m('pre', 'Pre-arrival', { state: 'done' }), m('in', 'Move-in', { state: 'done' }), m('daily', 'Daily life', { state: 'current', date: '2026-09-01' }),
  m('community', 'Community', { state: 'next' }), m('renew', 'Renewal', { state: 'later' }), m('out', 'Move-out', { state: 'later' }),
]
const dated = [
  m('nov', 'November rent', { date: '2026-11-01', state: 'done', stateText: 'Paid', valueText: '$820', row: 'gallery-row-nov' }),
  m('util', 'Utilities', { date: '2026-12-05', state: 'bad', stateText: 'Overdue', valueText: '$64' }),
  m('dec', 'December rent', { date: '2026-12-31', state: 'watch', stateText: 'Due in 9 days', valueText: '$820' }),
  m('fee', 'Parking fee', { date: '2027-01-15', state: 'later', valueText: '$40' }),
]
const spans = [
  m('lease', 'Lease', { date: '2026-08-15', end: '2027-07-31', state: 'current' }), m('access', 'Family access', { date: '2026-11-01', end: '2027-01-31', state: 'good' }),
  m('cover', 'Insurance cover', { date: '2026-09-01', end: '2026-12-28', state: 'watch', stateText: 'Ends soon' }),
]
const lanes = [
  m('t1', 'Ortiz visit', { lane: 'Sam', time: '10:00', start: 600, finish: 645, state: 'done' }), m('t2', 'Lee visit', { lane: 'Sam', time: '10:30', start: 630, finish: 675, state: 'current' }),
  m('t3', 'Group tour', { lane: 'Priya', time: '1:00', start: 780, finish: 840, state: 'next' }), m('t4', 'Video tour', { lane: 'Priya', time: '3:00', start: 900, finish: 930, state: 'later' }),
]
const parts = [
  m('back', 'Coming back to you', { value: 620, valueText: '$620', state: 'good' }), m('agreed', 'Agreed deductions', { value: 130, valueText: '$130', state: 'neutral' }),
  m('hold', 'On hold', { hidden: true, valueText: 'Being reviewed', state: 'watch' }),
]
const bars = [
  m('studio', 'Studio', { value: 1180, valueText: '$1,180', target: 1100, targetText: 'budget $1,100' }), m('two', 'Two bed', { value: 860, valueText: '$860' }),
  m('four', 'Four bed', { value: 720, valueText: '$720', projected: true }), m('new', 'New plan', { hidden: true, valueText: 'Fewer than 5' }),
]
const units = ['Bldg A', 'Bldg B'].flatMap((b, i) => ['1', '2'].flatMap((floor) => Array.from({ length: 6 }, (_, n) => m(`${b}-${floor}0${n + 1}`, `${floor}0${n + 1}`, {
  group: b, lane: floor, state: (['done', 'done', 'current', 'watch', 'later', 'later'] as const)[(n + i + Number(floor)) % 6], stateText: ['Done', 'Done', 'In work', 'Rework', 'Waiting', 'Waiting'][(n + i + Number(floor)) % 6],
}))))
const towers = ([['E-001', 'North', 94], ['E-002', 'North', 88], ['S-003', 'South', 91], ['S-004', 'South', 72], ['W-005', 'West', 83]] as const)
  .map(([code, region, v]) => m(code, code, { group: region, value: v, valueText: `${v}%`, state: v < 80 ? 'bad' : v < 90 ? 'watch' : 'good' }))
const terrain = (['Turns', 'Renewals', 'Close'] as const).flatMap((duty, d) => ['Wk 1', 'Wk 2', 'Wk 3', 'Wk 4'].map((week, w) => {
  const v = ((d * 7 + w * 5) % 11) + 1
  return m(`${duty}-${w}`, `${duty}, ${week}`, { group: duty, lane: week, value: v, valueText: String(v), state: 'neutral', projected: w > 2 })
}))
const river = [
  m('post', 'Post', { date: '2026-12-01', end: '2026-12-08', state: 'done', to: ['accrue'] }), m('accrue', 'Accrue', { date: '2026-12-09', end: '2026-12-15', state: 'done', to: ['review'] }),
  m('review', 'Review', { date: '2026-12-16', end: '2026-12-21', state: 'bad', stateText: 'Late', to: ['pack'] }), m('pack', 'Pack', { date: '2026-12-23', end: '2026-12-30', state: 'later', projected: true }),
]
const nodes = [
  m('draft', 'Draft', { valueText: '3 waiting', state: 'done', to: ['review'] }), m('review', 'Review', { valueText: '7 waiting', state: 'watch', to: ['send', 'back'] }),
  m('send', 'Send', { valueText: '1 waiting', state: 'neutral' }), m('back', 'Sent back', { valueText: '2', state: 'bad' }),
]
const steps = [['Q1', 30, 12], ['Q2', 45, 20], ['Q3', 38, 33], ['Q4', 60, 41]].flatMap(([q, est, measured]) => [
  m(`e${q}`, `Estimated, ${q}`, { group: 'Estimated', lane: String(q), value: Number(est), valueText: `$${est}k`, state: 'neutral', projected: true }),
  m(`v${q}`, `Measured, ${q}`, { group: 'Measured', lane: String(q), value: Number(measured), valueText: `$${measured}k`, state: 'good' }),
])
const dial = ['01-31', '03-15', '06-30', '09-15', '12-31'].map((d, i) => m(`ob${i}`, ['Annual report', 'Insurance', 'Mid-year pack', 'Audit', 'Year end pack'][i]!, { date: `2026-${d}`, state: i < 3 ? 'done' : 'next' }))
const gauges = [
  m('age', 'Dataset age', { value: 20, valueText: '20 hours', target: 24, targetText: '24 hours', state: 'good' }),
  m('cap', 'Concession used', { value: 92, valueText: '$92k', target: 100, targetText: '$100k', state: 'watch' }),
]
const cards = ([['a', 'Sign vendor terms', 'Needs me', '2026-12-20', 'bad'], ['b', 'Approve spend', 'Needs me', '2026-12-28', 'watch'], ['c', 'Roof quote', 'Waiting', '2026-12-15', 'neutral'], ['d', 'Spring plan', 'Coming up', '2027-01-10', 'later']] as const)
  .map(([id, label, lane, date, state]) => m(id, label, { lane, date, state }))
const arrows = [m('x1', 'Electric', { lane: 'Ana', group: 'Ben', valueText: '$24', state: 'watch' }), m('x2', 'Internet', { lane: 'Cam', group: 'Ana', valueText: '$15', state: 'done' })]

const SAMPLES: Readonly<Record<PictureKind, Omit<PictureData, 'kind'>>> = {
  journey: { title: 'Your lease year', marks: stages },
  flow: { title: 'How a repair moves', marks: ['You report it', 'Scheduled', 'Fixed', 'You rate it'].map((l, i) => m(`f${i}`, l)) },
  steps: { title: 'Document status', marks: [m('s1', 'Sent', { state: 'done' }), m('s2', 'In review', { state: 'current' }), m('s3', 'Verified', { state: 'later' })] },
  timeline: { title: 'What happened', marks: dated, today: TODAY },
  rail: { title: 'Charges and due dates', marks: dated, today: TODAY },
  span: { title: 'Periods against today', marks: spans, today: TODAY },
  calendar: { title: 'Visits', marks: dated, today: TODAY },
  lanes: { title: 'Tours by host', marks: lanes },
  ring: { title: 'Move-in checklist', marks: [m('r1', 'Photo ID', { state: 'done' }), m('r2', 'Insurance', { state: 'done' }), m('r3', 'Parking', { state: 'watch' }), m('r4', 'Keys', { state: 'later' })] },
  split: { title: 'Where your deposit is', marks: parts },
  bars: { title: 'Rent by plan', marks: bars },
  dots: { title: 'Payments', marks: dated.map((d, i) => ({ ...d, value: [820, 64, 820, 40][i] })) },
  tiles: { title: 'Turn board', marks: units },
  arrows: { title: 'Who owes whom', marks: arrows },
  skyline: { title: 'Occupancy by property', marks: towers },
  building: { title: 'Units by building', marks: units },
  terrain: { title: 'Work ahead by week', marks: terrain },
  river: { title: 'Close cycle', marks: river, today: TODAY },
  flowmap: { title: 'Notice approvals', marks: nodes },
  stairs: { title: 'Value record', marks: steps },
  daytheatre: { title: 'Team day', marks: lanes, limit: 720 },
  dial: { title: 'Obligations year', marks: dial, today: TODAY },
  gauge: { title: 'Against the limit', marks: gauges },
  swimlanes: { title: 'Work queue', marks: cards },
}

export const PICTURE_SAMPLES: readonly PictureData[] = [...PICTURE_KINDS, ...DEPTH_KINDS].map((kind) => ({ kind, ...SAMPLES[kind] }))

/** "Show me the best of it": the headline picture of each area (docs/visual-pages-plan.md, 3.6), with a line to say while presenting it. */
export const BEST_OF: readonly { kind: PictureKind; where: string; caption: string }[] = [
  { kind: 'skyline', where: 'Insights Home and Performance', caption: 'The portfolio as towers: tilt it, choose a property and open it.' },
  { kind: 'flowmap', where: 'Finance, why NOI moved', caption: 'What moved against budget, branch by branch, with the unexplained part shown as its own block.' },
  { kind: 'terrain', where: 'Work ahead', caption: 'The weeks to come by duty, with projected work hatched.' },
  { kind: 'river', where: 'Work cycles', caption: 'What holds up what, against today.' },
  { kind: 'daytheatre', where: 'The team day', caption: 'Who is where, hour by hour.' },
  { kind: 'building', where: 'Turn board and Crew schedule', caption: 'Every unit in its building, by colour and symbol.' },
  { kind: 'journey', where: 'Campus Living', caption: 'Where a resident is in the lease year, and what comes next.' },
  { kind: 'rail', where: 'Campus Family charges', caption: 'What is paid, what is due and when.' },
  { kind: 'lanes', where: 'Campus Leasing tour day', caption: 'Tours by host across the day.' },
  { kind: 'dial', where: 'Campus Connect', caption: 'A year of obligations on one dial.' },
]
