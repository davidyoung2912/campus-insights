export const CADENCES = [{ value: 'WEEKLY', label: 'Weekly' }, { value: 'MONTHLY', label: 'Monthly' }, { value: 'QUARTERLY', label: 'Quarterly' }] as const
export const MAX_ITEMS = 12

/** The in-app views an agenda item can open. The server allows only these. */
export const VIEWS = [
  { value: '/', label: 'Home' }, { value: '/performance', label: 'Performance' }, { value: '/finance', label: 'Finance' }, { value: '/asset', label: 'Asset' }, { value: '/facilities', label: 'Facilities' },
  { value: '/marketing', label: 'Marketing' }, { value: '/procurement', label: 'Procurement' }, { value: '/development', label: 'Capital projects' }, { value: '/partnerships', label: 'Partnerships' },
  { value: '/investor', label: 'Ownership reporting' }, { value: '/legal', label: 'Legal obligations' }, { value: '/analysis', label: 'Analysis' }, { value: '/work', label: 'Exceptions and actions' }, { value: '/me/reports', label: 'Reports' },
] as const

export const cadenceText = (code: string): string => CADENCES.find((c) => c.value === code)?.label ?? code
export const viewText = (route: string | null | undefined): string =>
  route?.startsWith('/datascope/a/') ? 'DataScope analysis' : VIEWS.find((v) => v.value === route)?.label ?? ''

/** A real calendar date as `YYYY-MM-DD`. */
export function isIsoDate(text: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(text)) return false
  const d = new Date(`${text}T00:00:00Z`)
  return !Number.isNaN(d.getTime()) && d.toISOString().startsWith(text)
}

export type AgendaDraft = { title: string; route: string }
export type PackForm = { title: string; cadence: string; next: string; items: AgendaDraft[] }

export const emptyPack = (): PackForm => ({ title: '', cadence: 'WEEKLY', next: '', items: [{ title: '', route: '' }] })

/** Field problems for a pack. `today` is a `YYYY-MM-DD` date passed in so the check stays pure. */
export function packProblems(f: PackForm, today: string): Record<string, string> {
  const e: Record<string, string> = {}
  if (!f.title.trim()) e.title = 'Give the pack a title.'
  if (!isIsoDate(f.next)) e.next = 'Use a date as YYYY-MM-DD.'
  else if (f.next < today) e.next = 'The next meeting cannot be in the past.'
  if (f.items.length === 0) e.items = 'Add at least one agenda item.'
  else if (f.items.some((i) => !i.title.trim())) e.items = 'Every agenda item needs a title.'
  else if (f.items.some((i) => !i.route)) e.items = 'Every agenda item needs a view to open.'
  return e
}

export const addItem = (items: readonly AgendaDraft[]): AgendaDraft[] => (items.length >= MAX_ITEMS ? [...items] : [...items, { title: '', route: '' }])
export const removeItem = (items: readonly AgendaDraft[], index: number): AgendaDraft[] => (items.length <= 1 ? [...items] : items.filter((_, i) => i !== index))
export const setItem = (items: readonly AgendaDraft[], index: number, patch: Partial<AgendaDraft>): AgendaDraft[] => items.map((it, i) => (i === index ? { ...it, ...patch } : it))
