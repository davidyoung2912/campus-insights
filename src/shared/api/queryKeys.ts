/**
 * Query keys. Every key starts with who is asking (user and active persona) so one person's cached data can never answer another's
 * request, and analytic keys add the scope, term and filters. The cache is also cleared on sign-out (see `session`).
 */
export interface KeyOwner {
  /** The signed-in user's public id. */
  userId: string
  /** The active persona code, or null for the user's default. */
  persona: string | null
}

export interface AnalyticsFilters {
  regionId?: string
  propertyId?: string
  academicTermId?: string
  comparison?: string
  [more: string]: string | undefined
}

/** Drops undefined values and sorts the keys, so equal filters always make equal keys. */
export function normaliseFilters(filters: AnalyticsFilters): Record<string, string> {
  return Object.fromEntries(Object.entries(filters).filter((e): e is [string, string] => e[1] !== undefined && e[1] !== '').sort(([a], [b]) => a.localeCompare(b)))
}

const root = (o: KeyOwner) => ['u', o.userId, 'p', o.persona ?? 'default'] as const

export const queryKeys = {
  me: (o: KeyOwner) => [...root(o), 'me'] as const,
  workspace: (o: KeyOwner) => [...root(o), 'workspace'] as const,
  filterContext: (o: KeyOwner) => [...root(o), 'filters', 'context'] as const,
  /** Work lists and records (actions, exceptions, notifications). `work(o)` alone is the prefix to invalidate after a change. */
  work: (o: KeyOwner, ...rest: readonly (string | Record<string, string>)[]) => [...root(o), 'work', ...rest] as const,
  /** Saved views, reports, schedules and export jobs. `reports(o)` alone is the prefix to invalidate after a change. */
  reports: (o: KeyOwner, ...rest: readonly (string | Record<string, string>)[]) => [...root(o), 'reports', ...rest] as const,
  /** Team pages, decisions, collections, follows and the report builder. `team(o)` alone is the prefix to invalidate after a change. */
  team: (o: KeyOwner, ...rest: readonly (string | Record<string, string>)[]) => [...root(o), 'team', ...rest] as const,
  /** The tool drawer: `tools(o)` is the list, with a code and the request it is one tool's result. */
  tools: (o: KeyOwner, ...rest: readonly string[]) => [...root(o), 'tools', ...rest] as const,
  /** Mycroft findings addressed to this person (M5): the list, one finding, the chip. `mycroft(o)` alone is the prefix a live hint invalidates. */
  /** Recommended next steps for a measure (Phase 27 C5). */
  recommendation: (o: KeyOwner, metricCode: string, propertyId: string) => [...root(o), 'recommendation', metricCode, propertyId] as const,
  mycroft: (o: KeyOwner, ...rest: readonly (string | Record<string, string>)[]) => [...root(o), 'mycroft', ...rest] as const,
  /** Campus Living: the resident's own record (`/living/me`). */
  /** Campus Family, Crew, Leasing or Connect: the person's own relationship (`/<app>/me`). */
  constituent: (o: KeyOwner, product: string) => [...root(o), 'constituent', product] as const,
  living: (o: KeyOwner) => [...root(o), 'living'] as const,
  /** Campus Living touchpoints and notification choices. `livingUpdates(o)` alone is the prefix to invalidate after an answer. */
  livingUpdates: (o: KeyOwner, ...rest: readonly string[]) => [...root(o), 'living-updates', ...rest] as const,
  /** Campus Living move-in: the readiness checklist, arrival slots and inspection (`readiness`, `arrival`, `inspection`). */
  livingMoveIn: (o: KeyOwner, ...rest: readonly string[]) => [...root(o), 'living-move-in', ...rest] as const,
  preferences: (o: KeyOwner) => [...root(o), 'preferences'] as const,
  analytics: (o: KeyOwner, name: string, filters: AnalyticsFilters = {}) => [...root(o), 'analytics', name, normaliseFilters(filters)] as const,
}
