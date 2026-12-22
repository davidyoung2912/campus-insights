/** The leasing consultant's pages (LSG13): slugs and small framework-free helpers. What a lead is, why it is queued and what contact is allowed are the server's decisions (LeasingDeskRules.cs). */
export const DESK_SLUGS = {
  inbox: 'unified-assigned-lead-inbox',
  ownership: 'lead-de-duplication-and-ownership',
  context: 'contact-preference-and-context-card',
  queue: 'next-best-follow-up-queue',
  timeline: 'omnichannel-interaction-timeline',
  share: 'availability-and-pricing-share-cards',
  tours: 'tour-scheduling-workbench',
  application: 'application-handoff-visibility',
  nextStep: 'prospect-specific-next-step-plan',
  escalation: 'human-escalation-from-leasing-concierge',
  activity: 'source-system-activity-capture',
  quality: 'consultant-coaching-and-quality-view',
} as const

export const DESK_TABS: Readonly<Record<keyof typeof DESK_SLUGS, 'leads' | 'followup' | 'desk' | 'quality'>> = {
  inbox: 'leads', ownership: 'leads', context: 'leads', queue: 'followup', timeline: 'followup', nextStep: 'followup', escalation: 'followup',
  share: 'desk', tours: 'desk', application: 'desk', activity: 'quality', quality: 'quality',
}

/** The address of a desk page, with the lead it is about. */
export const deskRoute = (page: keyof typeof DESK_SLUGS, leadId?: string): string => {
  const first: Partial<Record<keyof typeof DESK_SLUGS, true>> = { inbox: true, queue: true, share: true, activity: true }
  const base = `/leasing/${DESK_TABS[page]}${first[page] ? '' : `/${DESK_SLUGS[page]}`}`
  return leadId ? `${base}?lead=${encodeURIComponent(leadId)}` : base
}

export const LEAD_FILTERS = [
  { code: 'all', label: 'All' },
  { code: 'mine', label: 'Mine' },
  { code: 'unowned', label: 'No owner' },
  { code: 'waiting', label: 'Waiting' },
] as const
export type LeadFilter = (typeof LEAD_FILTERS)[number]['code']

export const filterLeads = <T extends { mine: boolean; owner: string | null; queueRank: number | null }>(leads: readonly T[], filter: LeadFilter): T[] =>
  leads.filter((l) => filter === 'all' || (filter === 'mine' ? l.mine : filter === 'unowned' ? l.owner === null : l.queueRank !== null))

/** The queue in the server's order of rules, oldest first within a rule. */
export const queueOf = <T extends { queueRank: number | null; firstAtUtc: string }>(leads: readonly T[]): T[] =>
  leads.filter((l) => l.queueRank !== null).sort((a, b) => a.queueRank! - b.queueRank! || a.firstAtUtc.localeCompare(b.firstAtUtc))

export const measureText = (m: { value: number | null; numerator: number; denominator: number }): string =>
  m.value === null ? 'Not available' : `${m.value}% (${m.numerator} of ${m.denominator})`
