/**
 * Where a notification leads. One place maps the server's type code to a route; the stored target route is not used (older ones name pages that do not exist).
 * A type this app does not know, or one with no page of its own (a target decision), gets no link rather than a guess.
 */
export interface NotificationLink { to: string; label: string }

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

const record = (base: string, label: string) => (id: string | undefined): NotificationLink | null => (id && GUID.test(id) ? { to: `${base}/${id}`, label } : null)
const page = (to: string, label: string) => (): NotificationLink => ({ to, label })

const LINKS: Readonly<Record<string, (id: string | undefined) => NotificationLink | null>> = {
  ACTION_ASSIGNED: record('/work/actions', 'Open the action'),
  ACTION_COMMENT: record('/work/actions', 'Open the action'),
  EXCEPTION: record('/work/exceptions', 'Open the exception'),
  EXCEPTION_SUMMARY: page('/work?tab=exceptions', 'Open exceptions'),
  DATA_FEED: page('/me/data-health', 'Open data health'),
  ACCESS_DELEGATION: page('/me/access', 'Open access'),
  REPORT_SHARED: page('/me/reports', 'Open reports'),
  EXPORT_READY: page('/me/reports', 'Open reports'),
}

export const notificationLink = (n: { typeCode: string; relatedEntityId?: string }): NotificationLink | null => LINKS[n.typeCode]?.(n.relatedEntityId) ?? null

/** The count on the alerts button. Nothing unread shows nothing; a large number is capped so the badge stays small. */
export const unreadBadge = (count: number): string | null => (count <= 0 ? null : count > 99 ? '99+' : String(count))
