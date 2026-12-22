/** Words and small rules for the cycle and commentary screens, framework-free. State, lateness and dates are decided by the server. */
export const STEP_STATES: Readonly<Record<string, { label: string; badge: string }>> = {
  WAITING: { label: 'Waiting', badge: '' },
  OPEN: { label: 'To do', badge: 'badge--info' },
  DONE: { label: 'Done', badge: 'badge--good' },
}

export const BLOCK_STATES: Readonly<Record<string, { label: string; badge: string }>> = {
  DRAFT: { label: 'Draft', badge: '' },
  SUBMITTED: { label: 'Waiting for review', badge: 'badge--info' },
  REVIEWED: { label: 'Reviewed', badge: 'badge--good' },
  LOCKED: { label: 'Locked', badge: 'badge--good' },
}

export type StepFilter = 'late' | 'open' | 'all'

export const filterSteps = <T extends { late: boolean; state: string }>(steps: readonly T[], filter: StepFilter): T[] =>
  steps.filter((s) => (filter === 'all' ? true : filter === 'late' ? s.late : s.state !== 'DONE'))

/** Steps grouped by step, in the order they first appear. */
export function byStep<T extends { code: string; title: string }>(steps: readonly T[]): { code: string; title: string; steps: T[] }[] {
  const groups = new Map<string, { code: string; title: string; steps: T[] }>()
  for (const s of steps) {
    const group = groups.get(s.code) ?? { code: s.code, title: s.title, steps: [] }
    group.steps.push(s)
    groups.set(s.code, group)
  }
  return [...groups.values()]
}

const MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']

/** "November 2026" from "2026-11-01". */
export const monthName = (date: string) => `${MONTHS[Number(date.slice(5, 7)) - 1] ?? ''} ${date.slice(0, 4)}`

/** The periods a cycle of this rhythm can be started for, newest first: recent ones and the next ones, from the business date. */
export function periodChoices(rhythm: string, today: string): { value: string; label: string }[] {
  const year = Number(today.slice(0, 4))
  const month = Number(today.slice(5, 7)) - 1
  const first = (y: number, m: number) => {
    const d = new Date(Date.UTC(y, m, 1))
    return d.toISOString().slice(0, 10)
  }
  if (rhythm === 'ANNUAL') return [year + 1, year].map((y) => ({ value: first(y, 0), label: String(y) }))
  if (rhythm === 'QUARTERLY') {
    const start = month - (month % 3)
    return [3, 0, -3].map((o) => {
      const value = first(year, start + o)
      return { value, label: `Quarter ${Math.floor((Number(value.slice(5, 7)) - 1) / 3) + 1} ${value.slice(0, 4)}` }
    })
  }
  return [2, 1, 0, -1, -2].map((o) => ({ value: first(year, month + o), label: monthName(first(year, month + o)) }))
}

/** What a place still needs: required subjects with nothing submitted. */
export const missing = (slots: readonly { required: boolean; status?: string | undefined }[]) => slots.filter((s) => s.required && (!s.status || s.status === 'DRAFT')).length

/** Blocks worth showing before a meeting: locked ones only. */
export const lockedBlocks = <T extends { slots: readonly { status?: string | undefined }[] }>(places: readonly T[]) =>
  places.map((p) => ({ ...p, slots: p.slots.filter((s) => s.status === 'LOCKED') })).filter((p) => p.slots.length > 0)
