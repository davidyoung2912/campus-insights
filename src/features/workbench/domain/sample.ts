/**
 * The Workbench drawers are static mocks (docs/drawers-mock-plan.md): every figure, person and event here is invented, and every drawer tells one story, about Union Yard (W-002),
 * which is full but under budget on net operating income. Nothing is read from or sent to the server.
 */
export type BenchDrawer = 'work' | 'case' | 'watch' | 'outcomes' | 'signals' | 'context' | 'explore' | 'compare' | 'trust' | 'whatif' | 'brief' | 'collaborate'

/** The picker's headings, in order. */
export const GROUPS = ['My Work', 'Understand', 'Share'] as const

/** One colour per group, for its tiles, heading and drawers' frames. Red and green are left to mean risk and done. */
export const GROUP_TONES: Record<(typeof GROUPS)[number], 'sky' | 'teal' | 'gold'> = { 'My Work': 'sky', Understand: 'teal', Share: 'gold' }

export interface DrawerInfo {
  id: BenchDrawer
  name: string
  group: (typeof GROUPS)[number]
  /** The question the drawer answers, on its picker tile. */
  question: string
  /** What the figures and entries in the drawer relate to, pinned at its top. */
  scope: string
  /** One line on the picker tile, so it says something before it is opened. */
  teaser: string
}

export const DRAWERS: readonly DrawerInfo[] = [
  { id: 'work', name: 'Work', group: 'My Work', question: 'What must I do?', scope: 'Your work · all properties', teaser: '3 due today' },
  { id: 'case', name: 'Case', group: 'My Work', question: 'Where have we got to?', scope: 'Union Yard · NOI variance', teaser: 'Step 3 of 5' },
  { id: 'watch', name: 'Watch', group: 'My Work', question: 'What am I keeping an eye on?', scope: 'Your watch list · Union Yard', teaser: '1 limit passed' },
  { id: 'outcomes', name: 'Outcomes', group: 'My Work', question: 'Did it work?', scope: 'Union Yard · actions since August', teaser: '1 has not moved' },
  { id: 'signals', name: 'Signals', group: 'Understand', question: 'What changed?', scope: 'Union Yard · year to date', teaser: '2 new findings' },
  { id: 'context', name: 'Context', group: 'Understand', question: 'What am I looking at?', scope: 'Union Yard · today', teaser: 'Union Yard at a glance' },
  { id: 'explore', name: 'Explore', group: 'Understand', question: 'What else is in the data?', scope: 'Union Yard · expenses to date', teaser: '3 saved views' },
  { id: 'compare', name: 'Compare', group: 'Understand', question: 'Is this unusual?', scope: 'Union Yard · similar properties', teaser: 'NOI gap stands out' },
  { id: 'trust', name: 'Trust', group: 'Understand', question: 'Can I rely on this?', scope: 'Union Yard · figures used here', teaser: '1 invoice missing' },
  { id: 'whatif', name: 'What If', group: 'Understand', question: 'What would change it?', scope: 'Union Yard · full-year run rate', teaser: '3 scenarios to weigh' },
  { id: 'brief', name: 'Brief', group: 'Share', question: 'What do I say about it?', scope: 'Union Yard · portfolio review', teaser: 'Ready for the 2:00 review' },
  { id: 'collaborate', name: 'Collaborate', group: 'Share', question: 'Who else is in it?', scope: 'Union Yard · NOI variance', teaser: '1 mention for you' },
]

export const PLACE = 'Union Yard'

export const WORK = {
  counts: [{ label: 'Open', value: 12 }, { label: 'Due today', value: 3 }, { label: 'Overdue', value: 1 }, { label: 'Waiting', value: 4 }],
  first: {
    title: 'Explain the utilities variance', where: 'Union Yard · November close', due: 'Today, 4:00 PM', from: 'Dana Ortiz',
    why: 'First because the 2:00 portfolio review depends on it and close locks tomorrow.',
  },
  today: [
    { title: 'Approve HVAC service quote', where: 'Union Yard · $4,850', tag: 'Approval' },
    { title: 'Review 6 expiring renewals', where: 'Union Yard · offers lapse Friday', tag: 'Leasing' },
  ],
  waiting: [
    { title: 'Corrected water invoice', who: 'Marcus Lee', age: '2 days' },
    { title: 'Turn schedule for Building C', who: 'Priya Raman', age: '4 days' },
  ],
  week: [
    { day: 'Thu', items: ['Month-end close locks'] },
    { day: 'Fri', items: ['Renewal offers lapse', 'Vendor scorecard due'] },
    { day: 'Mon', items: ['Regional budget check-in'] },
  ],
} as const

export const SIGNALS = {
  priority: {
    title: 'NOI is running under budget', figure: '−4.8%', figureNote: 'against plan, year to date', when: 'Detected today, 6:12 AM',
    matters: 'Occupancy is 95.8%, so the gap is on the cost side. At this rate the year closes about $212K short.',
    /** Monthly gap to budget, percent, oldest first. */
    trend: [-0.6, -0.9, -1.4, -2.2, -3.1, -3.9, -4.8],
    drivers: [{ label: 'Utilities', change: '+12.4%', share: 58 }, { label: 'Repairs', change: '+9.1%', share: 27 }, { label: 'Contract services', change: '+7.0%', share: 15 }],
    unknown: 'Whether usage or price moved: only cost is recorded for utilities.',
  },
  opportunities: [{ title: 'Renewal interest is up', where: 'Union Yard', note: '38 more replies than this week last year' }],
  watching: [
    { title: 'Work order backlog', note: 'Up 3 weeks in a row', level: 'Watch' },
    { title: 'Insurance certificate', note: 'Lift vendor, expires in 21 days', level: 'Due soon' },
  ],
} as const

export const CONTEXT = {
  code: 'W-002',
  about: 'West region · mixed-use, urban · 850 beds',
  status: 'Stabilized, under expense pressure',
  /** Trends are the last six months, oldest first; only their shape is drawn. */
  figures: [
    { label: 'Occupancy', value: '95.8%', note: 'Level with plan', trend: [95.1, 95.4, 95.2, 95.6, 95.7, 95.8], risk: false },
    { label: 'NOI vs plan', value: '−4.8%', note: 'Year to date', trend: [-0.9, -1.4, -2.2, -3.1, -3.9, -4.8], risk: true },
    { label: 'Collected', value: '98.1%', note: 'This term', trend: [97.6, 97.8, 98, 97.9, 98, 98.1], risk: false },
    { label: 'Open work orders', value: '47', note: 'Up 3 weeks', trend: [31, 33, 32, 36, 41, 47], risk: true },
  ],
  related: [
    { app: 'Leasing', note: '6 renewals lapse Friday' },
    { app: 'Crew', note: '47 open work orders, 5 past their date' },
    { app: 'Projects', note: 'Corridor lighting retrofit on schedule' },
  ],
  people: [
    { name: 'Dana Ortiz', role: 'Regional manager' },
    { name: 'Marcus Lee', role: 'Property manager' },
    { name: 'Priya Raman', role: 'Facilities lead' },
  ],
  activity: [
    { when: 'Today', what: 'Finding raised: NOI under budget' },
    { when: 'Tue', what: 'November utility invoices posted' },
    { when: 'Mon', what: 'HVAC service quote received' },
  ],
} as const

export const BRIEF = {
  meeting: 'Portfolio review · today, 2:00 PM',
  summary: [
    'Union Yard is 95.8% occupied, so revenue is holding.',
    'NOI is 4.8% under plan because costs are up, mostly utilities.',
    'We are asking for one week to separate usage from price before changing the budget.',
  ],
  points: [
    'Utilities are 58% of the cost gap, repairs 27%, contract services 15%.',
    'At the current rate the year closes about $212K short.',
    'A corrected water invoice is still to come and may move the utilities figure.',
  ],
  questions: [
    { q: 'Is this a leasing problem?', a: 'No. Occupancy is 95.8% and level with plan.', source: 'Occupancy, today' },
    { q: 'Is it usage or price?', a: 'Not known. Only cost is recorded for utilities.', source: 'Utility invoices, November' },
    { q: 'Is it one bad month?', a: 'No. The gap has widened over seven months.', source: 'NOI against plan, monthly' },
  ],
  decisions: ['Hold the budget or reforecast utilities?', 'Fund a usage audit for Building C?'],
} as const

export type CaseState = 'done' | 'current' | 'next'

export const CASE = {
  title: 'Union Yard NOI variance',
  step: 3,
  owner: 'Dana Ortiz',
  nextStep: 'Explain the utilities variance, due today at 4:00 PM.',
  timeline: [
    { kind: 'Finding', state: 'done', when: 'Today, 6:12 AM', title: 'NOI running under budget', note: 'Raised by Mycroft' },
    { kind: 'Analysis', state: 'done', when: 'Today, 8:40 AM', title: 'Cost gap split by account', note: 'Utilities lead, at 58%' },
    { kind: 'Discussion', state: 'current', when: 'Since 10:05 AM', title: 'Usage or price?', note: '4 replies, 1 waiting for you' },
    { kind: 'Task', state: 'next', when: 'Due today, 4:00 PM', title: 'Explain the utilities variance', note: 'Assigned to you' },
    { kind: 'Decision', state: 'next', when: 'Thursday', title: 'Hold the budget or reforecast', note: 'Before close locks' },
  ] satisfies readonly { kind: string; state: CaseState; when: string; title: string; note: string }[],
} as const

export const initials = (name: string) => name.split(' ').map((p) => p[0]).join('')

export type ThreadEntry = { kind: 'comment' | 'handoff' | 'decision'; who: string; when: string; text: string; mention?: boolean }

export const COLLABORATE = {
  anchor: { title: 'NOI −4.8% against plan', where: 'Union Yard · year to date' },
  thread: [
    { kind: 'comment', who: 'Dana Ortiz', when: '10:05 AM', text: 'NOI is 4.8% under plan at Union Yard. Is this usage or price?' },
    { kind: 'comment', who: 'Marcus Lee', when: '10:22 AM', text: 'Can’t tell yet: only cost is recorded. A corrected water invoice is still to come.' },
    { kind: 'comment', who: 'Priya Raman', when: '10:48 AM', text: 'Building C is furthest over on utilities. I can walk its meters Friday.' },
    { kind: 'handoff', who: 'Marcus Lee', when: '11:02 AM', text: 'Passed the variance explanation to you, due 4:00 PM.' },
    { kind: 'decision', who: 'Dana Ortiz', when: '11:20 AM', text: 'Take the question to the 2:00 review before changing the budget.' },
    { kind: 'comment', who: 'Dana Ortiz', when: '11:34 AM', text: '@You can you cover the utilities line in your explanation?', mention: true },
  ] satisfies readonly ThreadEntry[],
}

/** Whole thousands of dollars. The three accounts match the Signals drivers (their growth and share of the gap), and the gap annualizes to about $212K. */
export const EXPLORE = {
  accounts: [
    { label: 'Utilities', budget: 907, actual: 1020, over: 113 },
    { label: 'Repairs', budget: 576, actual: 628, over: 52 },
    { label: 'Contract services', budget: 416, actual: 445, over: 29 },
  ],
  total: { budget: 1899, actual: 2093, over: 194 },
  buildings: [{ label: 'Building C', over: 61 }, { label: 'Building A', over: 30 }, { label: 'Building B', over: 22 }],
  questions: ['Which months drove utilities?', 'How does Union Yard compare in West?', 'Which repairs repeated?'],
  saved: [
    { name: 'Utilities by building', note: 'Saved by you · Tuesday' },
    { name: 'West region expense per bed', note: 'Shared by Dana Ortiz' },
    { name: 'Repairs by category', note: 'Shared by Priya Raman' },
  ],
}

export type WatchState = 'passed' | 'close' | 'within'

/** Figures the person chose to follow. Each trend is the last six months, oldest first, drawn against the limit they set. */
export const WATCH = {
  items: [
    { name: 'Utilities against budget', limit: 'Tell me past 5% over', at: 5, now: '+12.4%', state: 'passed', note: 'Past the limit since September', trend: [2.1, 3.8, 5.6, 7.9, 10.2, 12.4] },
    { name: 'Open work orders', limit: 'Tell me past 50', at: 50, now: '47', state: 'close', note: '3 under, and up 3 weeks in a row', trend: [31, 33, 32, 36, 41, 47] },
    { name: 'Occupancy', limit: 'Tell me under 95%', at: 95, now: '95.8%', state: 'within', note: 'Holding above the limit', trend: [95.1, 95.4, 95.2, 95.6, 95.7, 95.8] },
    { name: 'Collected this term', limit: 'Tell me under 97%', at: 97, now: '98.1%', state: 'within', note: 'Holding above the limit', trend: [97.6, 97.8, 98, 97.9, 98, 98.1] },
  ] satisfies readonly { name: string; limit: string; at: number; now: string; state: WatchState; note: string; trend: number[] }[],
  waiting: [
    { name: 'Corrected water invoice', note: 'Tell me when it posts · asked of Marcus Lee' },
    { name: 'December utility invoices', note: 'Tell me when they post · expected in January' },
  ],
}

/** Union Yard beside similar properties and its own last year. Utilities per bed is the Explore actual ($1,020K) over its 850 beds. */
export const COMPARE = {
  peers: 'Four similar properties: urban, mixed-use, 600 to 1,000 beds, same academic calendar.',
  measures: [
    { name: 'NOI against plan', note: 'The gap, year to date', rows: [{ label: 'Union Yard', value: 4.8, shown: '−4.8%' }, { label: 'Similar, middle', value: 1.1, shown: '−1.1%' }, { label: 'Last year', value: 0.7, shown: '−0.7%' }] },
    { name: 'Utilities per bed', note: 'Year to date', rows: [{ label: 'Union Yard', value: 1200, shown: '$1,200' }, { label: 'Similar, middle', value: 1085, shown: '$1,085' }, { label: 'Last year', value: 1070, shown: '$1,070' }] },
    { name: 'Occupancy', note: 'Today', rows: [{ label: 'Union Yard', value: 95.8, shown: '95.8%' }, { label: 'Similar, middle', value: 94.9, shown: '94.9%' }, { label: 'Last year', value: 95.1, shown: '95.1%' }] },
  ],
  ranks: [
    { measure: 'NOI gap', rank: '5th', lowest: '−2.0%', highest: '+0.6%' },
    { measure: 'Utilities per bed', rank: '4th', lowest: '$990', highest: '$1,230' },
    { measure: 'Occupancy', rank: '2nd', lowest: '93.2%', highest: '96.4%' },
  ],
}

export const TRUST = {
  verdict: 'Good enough to raise, not to close',
  why: 'November is not locked yet and one corrected invoice is still to come, so the utilities figure may move.',
  fresh: [
    { figure: 'Occupancy', when: 'Today, 6:00 AM', provisional: false },
    { figure: 'Work orders', when: 'Today, 5:45 AM', provisional: false },
    { figure: 'Utility invoices', when: 'Posted Tuesday', provisional: true },
    { figure: 'NOI against plan', when: 'November, close locks tomorrow', provisional: true },
  ],
  missing: [
    { name: 'Corrected water invoice', note: 'Asked of Marcus Lee, 2 days ago' },
    { name: 'December utility invoices', note: 'Expected in January' },
  ],
  definitions: [
    { term: 'NOI', meaning: 'Operating revenue less operating expenses.' },
    { term: 'Against plan', meaning: 'Actual less budget, as a share of budget.' },
    { term: 'Occupancy', meaning: 'Occupied beds out of rentable beds.' },
  ],
  unrecorded: 'Utility usage. Only cost is recorded, so usage cannot be separated from price.',
}

export type OutcomeState = 'moved' | 'flat' | 'early'

/** Earlier actions at Union Yard and what their figure did afterwards. A figure that moved is not shown to have moved because of the action. */
export const OUTCOMES: readonly { action: string; who: string; when: string; state: OutcomeState; measure: string; before: string; since: string; note: string }[] = [
  { action: 'Renewal outreach brought forward', who: 'Marcus Lee', when: 'Done in November', state: 'moved', measure: 'Renewal replies', before: '112', since: '150', note: '38 more than the same week last year.' },
  { action: 'Repeat HVAC repairs reviewed', who: 'Priya Raman', when: 'Done in October', state: 'flat', measure: 'Repairs against budget', before: '+8.8%', since: '+9.1%', note: 'Two months on, the figure has not come down.' },
  { action: 'Corridor lighting retrofit', who: 'Priya Raman', when: 'Under way since August', state: 'early', measure: 'Utilities against budget', before: '+3.8%', since: '+12.4%', note: 'Not finished, so the figure says little about it yet.' },
]

/**
 * The year-end gap at the current rate ($212K, as in Signals) split in the shares of the Explore accounts: utilities $124K, repairs $57K, contract services $31K.
 * The occupancy figure is a stated assumption. Whole thousands of dollars.
 */
export const WHAT_IF = {
  base: 212,
  scenarios: [
    { name: 'Utilities halfway back', change: 'Half the utilities overspend stops', gap: 150 },
    { name: 'Utilities on budget', change: 'All of the utilities overspend stops', gap: 88 },
    { name: 'One point more occupancy', change: '95.8% to 96.8%, costs unchanged', gap: 117 },
  ],
  assumptions: [
    'The current rate holds for a full year.',
    'Each change takes effect at once and nothing else moves.',
    'One point of occupancy is worth about $95K a year.',
  ],
}
