import { isShareLink } from '../share/shareRoutes'

/**
 * Where a notification leads. One place maps the server's type code to a route; the stored target route is not used (older ones name pages that do not exist),
 * except for a page a colleague sent, and then only when it is a plain path in an allowed area.
 * A type this app does not know, or one with no page of its own (a target decision), gets no link rather than a guess.
 */
export interface NotificationLink { to: string; label: string }

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

const record = (base: string, label: string) => (id: string | undefined): NotificationLink | null => (id && GUID.test(id) ? { to: `${base}/${id}`, label } : null)
const page = (to: string, label: string) => (): NotificationLink => ({ to, label })

const LINKS: Readonly<Record<string, (id: string | undefined) => NotificationLink | null>> = {
  ACTION_ASSIGNED: record('/work/actions', 'Open the action'),
  ACTION_COMMENT: record('/work/actions', 'Open the action'),
  ACTION_MENTION: record('/work/actions', 'Open the action'),
  ACTION_ESCALATED: record('/work/actions', 'Open the action'),
  ACTION_SHARED: record('/work/actions', 'Open the action'),
  ACTION_HANDOFF: record('/work/actions', 'Open the action'),
  HANDOFF_ACCEPTED: record('/work/actions', 'Open the action'),
  HANDOFF_RETURNED: record('/work/actions', 'Open the action'),
  ACTION_REQUEST: record('/work/actions', 'Open the question'),
  ACTION_ANSWERED: record('/work/actions', 'Open the answer'),
  EXCEPTION: record('/work/exceptions', 'Open the exception'),
  EXCEPTION_OWNER: record('/work/exceptions', 'Open the exception'),
  EXCEPTION_OVERDUE: record('/work/exceptions', 'Open the exception'),
  REMINDER_EXCEPTION: record('/work/exceptions', 'Open the exception'),
  REMINDER_ACTION: record('/work/actions', 'Open the action'),
  EXCEPTION_SUMMARY: page('/work?tab=exceptions', 'Open exceptions'),
  DATA_FEED: page('/me/data-health#sect-data-health-datasets', 'Open datasets'),
  ACCESS_DELEGATION: page('/me/access#sect-access-review', 'Open access review'),
  REPORT_SHARED: page('/me/reports#sect-reports-reports', 'Open reports'),
  EXPORT_READY: page('/me/reports#sect-reports-reports', 'Open reports'),
  EXPORT_FAILED: page('/me/reports#sect-reports-reports', 'Open reports'),
  NOTE_REPLY: page('/me/team', 'Open the team page'),
  NOTE_MENTION: page('/me/team', 'Open the team page'),
  FOLLOW_PROPERTY: page('/me/following', 'Open what you follow'),
  FOLLOW_ACTION: record('/work/actions', 'Open the action'),
  CASE_LEAD_OFFER: record('/work/cases', 'Open the case'),
  CASE_LEAD_ANSWERED: record('/work/cases', 'Open the case'),
  CASE_ADDED: record('/work/cases', 'Open the case'),
  // A Mycroft finding (M3). Its own screen arrives in M5; until then the alerts page is where the notice is read.
  MYCROFT_FINDING: (id) => (id && GUID.test(id) ? { to: `/findings/${id}`, label: 'Open the finding' } : { to: '/alerts', label: 'Open alerts' }),
}

const NOTE_ROUTE = /^\/me\/team\?propertyId=[0-9a-f-]{36}&note=[0-9a-f-]{36}$/i

/** Blockers and questions are about a record or a figure, not themselves, so the server's address is used when it has exactly the expected shape. */
const PLACE_ROUTE = /^\/work\/places\/threads\/[0-9a-f-]{36}$/i
const ANNOUNCEMENT_ROUTE = /^\/(work\/announcements\/[0-9a-f-]{36}|(living|leasing)\/team\/announcements)$/i
const DAY_ROUTE = /^\/(work|living\/team)\/day$/
const WORK_ROUTE = /^\/work\/(actions|cases)\/[0-9a-f-]{36}$/i
const FIGURE_ROUTE = /^\/(reviews\/[a-z-]+|performance\/properties\/[0-9a-f-]{36})(\?propertyId=[0-9a-f-]{36})?$/i

export const notificationLink = (n: { typeCode: string; relatedEntityId?: string; targetRoute?: string }): NotificationLink | null => {
  if (n.typeCode === 'SHARED_PAGE') return n.targetRoute && isShareLink(n.targetRoute) ? { to: n.targetRoute, label: 'Open the page' } : null
  // A reply or mention opens the note itself (G13), when the server's address is exactly that.
  if ((n.typeCode === 'NOTE_REPLY' || n.typeCode === 'NOTE_MENTION') && n.targetRoute && NOTE_ROUTE.test(n.targetRoute)) return { to: n.targetRoute, label: 'Open the note' }
  // Conversations on a place, announcements and the day book open the page the server named, when it is one of theirs.
  if (n.typeCode.startsWith('THREAD_') && n.targetRoute && PLACE_ROUTE.test(n.targetRoute)) return { to: n.targetRoute, label: 'Open the conversation' }
  if (n.typeCode.startsWith('ANNOUNCEMENT')) return n.targetRoute && ANNOUNCEMENT_ROUTE.test(n.targetRoute) ? { to: n.targetRoute, label: 'Open the announcement' } : null
  if (n.typeCode === 'DAY_PASSED' || n.typeCode === 'DAY_ACKNOWLEDGED') return n.targetRoute && DAY_ROUTE.test(n.targetRoute) ? { to: n.targetRoute, label: 'Open the day book' } : null
  if (n.typeCode === 'BLOCKER_WAITING' || n.typeCode === 'BLOCKER_CLEARED') return n.targetRoute && WORK_ROUTE.test(n.targetRoute) ? { to: n.targetRoute, label: 'Open the work' } : null
  if (n.typeCode === 'FIGURE_QUESTION' || n.typeCode === 'FIGURE_ANSWERED') return n.targetRoute && FIGURE_ROUTE.test(n.targetRoute) ? { to: n.targetRoute, label: 'Open the figure' } : null
  // A hand-off opens the review it came from.
  if (n.typeCode === 'REVIEW_HANDOFF' || n.typeCode === 'REVIEW_HANDOFF_PRIVATE') return n.targetRoute && FIGURE_ROUTE.test(n.targetRoute) ? { to: n.targetRoute, label: 'Open the review' } : null
  return LINKS[n.typeCode]?.(n.relatedEntityId) ?? null
}

/** Notices that ask the reader to do something (RSP-06); every other notice is for information. */
const ACTION_NEEDED: ReadonlySet<string> = new Set(['EXCEPTION_OWNER', 'EXCEPTION_OVERDUE', 'ACTION_ASSIGNED', 'ACTION_REQUEST', 'ACTION_HANDOFF', 'HANDOFF_RETURNED', 'REMINDER_EXCEPTION', 'REMINDER_ACTION', 'CASE_LEAD_OFFER', 'BLOCKER_WAITING', 'FIGURE_QUESTION', 'REVIEW_HANDOFF', 'REVIEW_HANDOFF_PRIVATE', 'ANNOUNCEMENT_CONFIRM', 'ANNOUNCEMENT_APPROVAL', 'ANNOUNCEMENT_RETURNED', 'ANNOUNCEMENT_QUESTION', 'DAY_PASSED'])

export const actionNeeded = (typeCode: string): boolean => ACTION_NEEDED.has(typeCode)

/** The count on the alerts button. Nothing unread shows nothing; a large number is capped so the badge stays small. */
export const unreadBadge = (count: number): string | null => (count <= 0 ? null : count > 99 ? '99+' : String(count))
