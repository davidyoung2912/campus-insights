/**
 * Show me (docs/visual-pages-plan.md, 3.4): fixed sentences over facts the page already has, in a stable order. No totals, no cause, no promise, nothing worked out from a
 * hidden value. Each app's domain folder turns its response into facts; this orders them and words them. Framework-free.
 */
import { dayText, type Mark } from './model'

export const FACT_KINDS = ['overdue', 'due-soon', 'current', 'next', 'done'] as const
export type FactKind = (typeof FACT_KINDS)[number]

export interface Fact {
  markId: string
  kind: FactKind
  /** What it is, as the server named it. */
  name: string
  /** `YYYY-MM-DD` from the server. */
  date?: string
}

export interface Point { markId: string; text: string }

/** Most points in one walk-through (a starting value, untuned). */
export const SHOW_ME_MAX = 5

const SENTENCES: Readonly<Record<FactKind, (name: string, on: string) => string>> = {
  overdue: (n, on) => `${n} is overdue${on ? `. It was due ${on}` : ''}.`,
  'due-soon': (n, on) => `${n} is due ${on || 'soon'}.`,
  current: (n) => `You are here: ${n}.`,
  next: (n, on) => `Next: ${n}${on ? `, ${on}` : ''}.`,
  done: (n) => `${n} is done.`,
}

/** Overdue, then due soon, then where you are, what is next and what is done; by date within each. */
export function showMePoints(facts: readonly Fact[]): Point[] {
  return facts
    .map((f, i) => ({ f, i }))
    .sort((a, b) => FACT_KINDS.indexOf(a.f.kind) - FACT_KINDS.indexOf(b.f.kind) || (a.f.date ?? '').localeCompare(b.f.date ?? '') || a.i - b.i)
    .slice(0, SHOW_ME_MAX)
    .map(({ f }) => ({ markId: f.markId, text: SENTENCES[f.kind](f.name, f.date ? dayText(f.date) : '') }))
}

/** A plain default for a picture without its own rules: the marks' own states. Hidden values give no point. */
export function factsFromMarks(marks: readonly Mark[]): Fact[] {
  const kinds: Partial<Record<NonNullable<Mark['state']>, FactKind>> = { bad: 'overdue', watch: 'due-soon', current: 'current', next: 'next' }
  return marks.flatMap((m) => {
    const kind = m.state && !m.hidden ? kinds[m.state] : undefined
    if (!kind) return []
    // The server's own state word wins over ours, so "bad" is never called overdue when the server said something else.
    if (m.stateText && (kind === 'overdue' || kind === 'due-soon') && !/overdue|due/i.test(m.stateText)) return []
    return [{ markId: m.id, kind, name: m.label, date: m.date }]
  })
}
