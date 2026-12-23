export const MIN_SEARCH = 2
export const MAX_SEARCH = 80

const KIND: Record<string, string> = { PROPERTY: 'Properties', ACTION: 'Actions', METRIC: 'Metrics', PROJECT: 'Projects', REPORT: 'Reports', BUILDING: 'Buildings', UNIT: 'Units', LEASE: 'Leases', VENDOR: 'Vendors', EQUIPMENT: 'Equipment', CAMPUS: 'Campuses', DEAL: 'Deals' }
export const kindText = (kind: string): string => KIND[kind] ?? kind
export const KIND_ORDER = ['PROPERTY', 'BUILDING', 'UNIT', 'LEASE', 'ACTION', 'METRIC', 'PROJECT', 'CAMPUS', 'DEAL', 'VENDOR', 'EQUIPMENT', 'REPORT'] as const

/** The search text as it will be sent: whitespace collapsed. Null when it is too short or too long, so nothing is sent. */
export function normaliseQuery(text: string): string | null {
  const t = text.split(/\s+/).filter(Boolean).join(' ')
  return t.length >= MIN_SEARCH && t.length <= MAX_SEARCH ? t : null
}

export type Hit = { kind: string; id?: string | null; title: string; subtitle?: string | null; route: string }

/** Groups hits by kind in a fixed order, dropping kinds with no hits. A kind this app does not know goes last under its own code. */
export function groupHits(hits: readonly Hit[]): { kind: string; label: string; hits: Hit[] }[] {
  const known = KIND_ORDER.filter((k) => hits.some((h) => h.kind === k))
  const other = [...new Set(hits.map((h) => h.kind))].filter((k) => !(KIND_ORDER as readonly string[]).includes(k))
  return [...known, ...other].map((kind) => ({ kind, label: kindText(kind), hits: hits.filter((h) => h.kind === kind) }))
}

/** A route from the server is followed only when it is an in-app path: it starts with one slash and is not a protocol-relative or absolute URL. */
export const safeRoute = (route: string): string => (/^\/(?!\/)[^\s:]*$/.test(route) ? route : '/')
