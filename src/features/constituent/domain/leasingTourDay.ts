/** The tour coordinator's pages (LSG14): slugs and addresses. What a tour may do, who is eligible and when a day closes are the server's decisions (LeasingTourDayRules.cs). */
export const TOUR_DAY_SLUGS = {
  roster: 'daily-tour-roster-and-capacity-board',
  checkIn: 'visitor-check-in-and-identity-match',
  route: 'property-specific-tour-route',
  points: 'tour-talking-points-and-verified-feature-notes',
  credential: 'self-guided-tour-credential-console',
  events: 'tour-access-and-entry-event-monitor',
  readiness: 'model-unit-and-property-readiness-check',
  outcome: 'tour-outcome-capture',
  noShow: 'no-show-and-reschedule-workflow',
  exception: 'tour-exception-and-safety-escalation',
  messages: 'tour-day-communications',
  closeout: 'tour-operations-closeout',
} as const

export type TourDayPage = keyof typeof TOUR_DAY_SLUGS

export const TOUR_DAY_TABS: Readonly<Record<TourDayPage, 'today' | 'access' | 'outcomes' | 'closeout'>> = {
  roster: 'today', checkIn: 'today', route: 'today', points: 'today', credential: 'access', events: 'access', readiness: 'access',
  outcome: 'outcomes', noShow: 'outcomes', exception: 'outcomes', messages: 'closeout', closeout: 'closeout',
}

const FIRST: ReadonlySet<TourDayPage> = new Set(['roster', 'credential', 'outcome', 'messages'])

/** The address of a tour day page, keeping the date being looked at. */
export const tourDayRoute = (page: TourDayPage, date?: string): string => {
  const base = `/leasing/${TOUR_DAY_TABS[page]}${FIRST.has(page) ? '' : `/${TOUR_DAY_SLUGS[page]}`}`
  return date ? `${base}?date=${encodeURIComponent(date)}` : base
}

export const PARTY_OPTIONS = ['1', '2', '3', '4'].map((n) => ({ value: n, label: n }))
