import type { Build } from '../next'

/**
 * The shape of one app's Intelligence page, as data. It describes a proposal: which agents would help, what each would do, and where each would stop. An agent is labelled
 * Partly built or Built only when the demonstration already does that part today, and `today` says which part. src/gates/aboutIntelligence.test.ts keeps it honest.
 */

/** How far an agent may go on its own, in plain words. Nothing is ever allowed to decide something consequential. */
export type Reach = 'Explains and drafts' | 'Prepares for approval' | 'Handles routine steps'
export const REACHES: readonly Reach[] = ['Explains and drafts', 'Prepares for approval', 'Handles routine steps']

export const REACH_MEANING: Readonly<Record<Reach, string>> = {
  'Explains and drafts': 'It reads, summarizes and writes a first version. A person checks it before it is used for anything.',
  'Prepares for approval': 'It lines up a task, a shortlist or a plan. Nothing changes until an authorized person says yes.',
  'Handles routine steps': 'It may do small, reversible, pre-approved things, such as a reminder or a confirmed booking, and it leaves a record every time.',
}

export interface Agent {
  key: string
  name: string
  status: Build
  /** One approachable sentence. */
  role: string
  helps: string
  wakes: string
  does: readonly string[]
  hands: string
  reach: Reach
  never: string
  value: string
  /** What the demonstration does today toward this (empty for Proposed with nothing under it). */
  today: string
}

export interface Card { title: string; text: string }
export interface Measure { goal: string; measure: string; guardrail: string }

export interface AppPlan {
  headline: string
  lead: string
  why: readonly string[]
  /** How the intelligence is shaped to this app and its people, not borrowed from another. */
  tailored: readonly Card[]
  /** The same moment without it and with it. */
  moments: readonly { title: string; before: string; after: string }[]
  agents: readonly Agent[]
  /** What this app hands to, or receives from, the others. */
  connects: readonly Card[]
  never: readonly string[]
  /** The order we would build it in, safest and most useful first. */
  rollout: readonly Card[]
  measures: readonly Measure[]
  faq: readonly { q: string; a: string }[]
}

export const agent = (
  key: string, name: string, status: Build, role: string, helps: string, wakes: string, does: readonly string[], hands: string, reach: Reach, never: string, value: string, today = '',
): Agent => ({ key, name, status, role, helps, wakes, does, hands, reach, never, value, today })

export const cards = (rows: readonly (readonly [string, string])[]): readonly Card[] => rows.map(([title, text]) => ({ title, text }))
export const moments = (rows: readonly (readonly [string, string, string])[]): AppPlan['moments'] => rows.map(([title, before, after]) => ({ title, before, after }))
export const measures = (rows: readonly (readonly [string, string, string])[]): readonly Measure[] => rows.map(([goal, measure, guardrail]) => ({ goal, measure, guardrail }))
export const faqs = (rows: readonly (readonly [string, string])[]): AppPlan['faq'] => rows.map(([q, a]) => ({ q, a }))
