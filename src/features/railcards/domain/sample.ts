/** Invented content for the mock cards; Recently Changed tells the Workbench drawers' story about Union Yard. Nothing is read from or sent to the server. */
export interface SampleChange {
  id: string
  /** A Mycroft finding, set apart from the routine updates. */
  finding: boolean
  title: string
  where: string
  who: string
  when: string
}

export const CHANGED_SINCE = 'Since your last visit, yesterday 4:10 PM'

export const CHANGES: readonly SampleChange[] = [
  { id: 'noi', finding: true, title: 'NOI is now 4.8% under budget', where: 'Union Yard', who: 'Mycroft', when: '6:12 AM' },
  { id: 'forecast', finding: false, title: 'Budget forecast revised', where: 'Union Yard', who: 'Dana Ortiz', when: '2 hours ago' },
  { id: 'renewals', finding: false, title: '6 renewal offers sent', where: 'Union Yard', who: 'Leasing', when: '3 hours ago' },
  { id: 'orders', finding: false, title: '4 work orders opened', where: 'Union Yard · Building C', who: 'Crew', when: '5 hours ago' },
]

export interface SampleScope {
  id: string
  name: string
  period: string
  properties: string
  scenario: string
}

/** The Active Scope mock's choices. The first is the one it opens on. None of them is wired to the context bar. */
export const SCOPES: readonly SampleScope[] = [
  { id: 'union', name: 'Union Yard', period: 'Year to date', properties: '1 of 16', scenario: 'Current budget' },
  { id: 'west', name: 'West region', period: 'Year to date', properties: '4 of 16', scenario: 'Current budget' },
  { id: 'all', name: 'All properties', period: 'Year to date', properties: '16 of 16', scenario: 'Revised forecast' },
]

/** How many parts of the page the sample scope says it affects. */
export const SCOPE_PARTS = 6

export interface SampleFeed {
  name: string
  delayed: boolean
  updated: string
}

export const LAST_REFRESHED = 'Today, 10:42 AM'

export const FEEDS: readonly SampleFeed[] = [
  { name: 'Financial', delayed: false, updated: '10:42 AM' },
  { name: 'Leasing', delayed: false, updated: '10:30 AM' },
  { name: 'Maintenance', delayed: true, updated: '4 hours ago' },
]

/** What the delayed feed touches, so a delay is not read as a change in performance. */
export const DELAY_AFFECTS = 'Work order counts and repair costs may be behind. Other figures are not affected.'

export interface SampleProperty {
  id: string
  name: string
  note: string
}

/** What the Comparison Tray mock opens with. */
export const TRAY_START: readonly SampleProperty[] = [
  { id: 'union', name: 'Union Yard', note: 'NOI 4.8% under budget' },
  { id: 'maple', name: 'Maple Court', note: 'NOI 0.6% over budget' },
  { id: 'foundry', name: 'Foundry Lofts', note: 'NOI 1.1% under budget' },
]

/** The property the mock treats as the one on this page, for its add button. */
export const PAGE_PROPERTY: SampleProperty = { id: 'harbor', name: 'Harbor Row', note: 'NOI 2.3% over budget' }

export const SAMPLE_NOTE = 'Ask Marcus about the corrected water invoice before the 2:00 review.'

export interface SyncItem {
  name: string
  /** Waits to be sent while the pretend connection is off. */
  held: boolean
}

export const LAST_SYNC = '10:42 AM'

export const SYNC_ITEMS: readonly SyncItem[] = [
  { name: 'Variance comment', held: true },
  { name: 'Quick note', held: true },
  { name: 'Watch list', held: false },
]

/** The case the Workflow Progress mock follows: the same story as the Case drawer, kept here because one feature does not import another. */
export const CASE_TITLE = 'Union Yard NOI variance'
export const CASE_STEPS: readonly { name: string; state: 'done' | 'current' | 'next' }[] = [
  { name: 'Finding', state: 'done' },
  { name: 'Analysis', state: 'done' },
  { name: 'Discussion', state: 'current' },
  { name: 'Task', state: 'next' },
  { name: 'Decision', state: 'next' },
]
export const NEXT_STEP = 'Explain the utilities variance, due today at 4:00 PM.'
export const BLOCKER = 'Waiting on a corrected water invoice, asked of Marcus Lee 2 days ago.'

export interface SampleEvent {
  id: string
  title: string
  who: string
  when: string
}

/** What the Live Activity mock receives, in the order it arrives. */
export const LIVE_EVENTS: readonly SampleEvent[] = [
  { id: 'reply', title: 'New reply on the NOI variance', who: 'Priya Raman', when: '11:41 AM' },
  { id: 'invoice', title: 'Corrected water invoice received', who: 'Marcus Lee', when: '11:43 AM' },
  { id: 'order', title: 'Work order opened in Building C', who: 'Crew', when: '11:44 AM' },
]

export interface SamplePerson {
  name: string
  editing: boolean
  where: string
}

export const PEOPLE_HERE: readonly SamplePerson[] = [
  { name: 'Dana Ortiz', editing: false, where: 'NOI variance thread' },
  { name: 'Marcus Lee', editing: true, where: 'Utilities comment' },
]

export interface SampleFocus {
  id: string
  title: string
  where: string
  due: string
}

/** What the My Focus mock puts first, most pressing first: the same work the Work drawer lists. */
export const FOCUS: readonly SampleFocus[] = [
  { id: 'variance', title: 'Explain the utilities variance', where: 'Union Yard · November close', due: 'Today, 4:00 PM' },
  { id: 'quote', title: 'Approve HVAC service quote', where: 'Union Yard · $4,850', due: 'Today' },
  { id: 'renewals', title: 'Review 6 expiring renewals', where: 'Union Yard', due: 'Friday' },
]
