/** Words for publishing outward (collaboration C9). The server decides who may publish and what is closed. */
export const KIND_LABEL: Record<string, string> = { CREW_JOB: 'Vendor job', CONNECT_PACKAGE: 'University package', OWNER: 'Owner' }

export const kindLabel = (kind: string) => KIND_LABEL[kind] ?? kind

/** The badge and words for a record in the list: a late reply first, then a waiting one, then whether it is closed. */
export function targetState(t: { waitingSinceUtc?: string | null; late: boolean; closedReason?: string | null }): { badge: string; label: string } {
  if (t.waitingSinceUtc) return t.late ? { badge: 'badge--bad', label: 'Reply late' } : { badge: 'badge--watch', label: 'Reply waiting' }
  return t.closedReason ? { badge: 'badge--neutral', label: 'Closed' } : { badge: 'badge--info', label: 'Open' }
}
