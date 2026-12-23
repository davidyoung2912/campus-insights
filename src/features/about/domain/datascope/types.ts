import type { Card } from '../agents/types'
import type { Walkthrough, Theme } from '../collaboration/types'
import type { Build } from '../next'

/**
 * The shape of one app's DataScope page, as data. A capability is labelled Built only when the demonstration does it today and Proposed otherwise; an app with nothing built has
 * no demonstration and no method gallery. src/gates/aboutDataScope.test.ts keeps it honest against the dataset registry. Campus Family has no page: DataScope is not there.
 */
export interface ScopeData { name: string; answers: string; splitBy: string; who: string }

export interface ScopePlan {
  headline: string
  lead: string
  /** The page's few big figures. Counts of what is built, never results. */
  stats: readonly { value: string; label: string }[]
  why: readonly string[]
  principles: readonly Card[]
  moments: readonly { title: string; before: string; after: string }[]
  /** Questions a person here would ask. */
  questions: readonly string[]
  /** Ids of the worked examples (showcase.ts) this page can play. Empty where nothing is built. */
  demos: readonly string[]
  themes: readonly Theme[]
  walkthroughs: readonly Walkthrough[]
  datasets: readonly ScopeData[]
  people: readonly Card[]
  safeguards: readonly string[]
  next: readonly { title: string; status: Build; text: string }[]
  faq: readonly { q: string; a: string }[]
}

export const data = (rows: readonly (readonly [string, string, string, string])[]): readonly ScopeData[] => rows.map(([name, answers, splitBy, who]) => ({ name, answers, splitBy, who }))
