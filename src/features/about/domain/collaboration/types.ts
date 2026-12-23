import type { Build } from '../next'
import type { Card } from '../agents/types'

/**
 * The shape of one app's Collaboration page, as data: how people work together in that app and across the apps beside it. A capability is labelled Built only when the
 * demonstration does it today, Partly built when some of it is there, and Proposed otherwise. src/gates/aboutCollaboration.test.ts keeps it honest.
 */

export interface Way { title: string; status: Build; text: string; points: readonly string[] }
export interface Theme { id: string; title: string; lead: string; ways: readonly Way[] }
export interface Walkthrough { title: string; lead: string; steps: readonly Card[] }
/** Who this app's people work with, what crosses, how, and what never does. */
export interface Link { with: string; crosses: string; how: string; never: string }

export interface CollabPlan {
  headline: string
  lead: string
  /** Why working together matters for this app, in its own terms. */
  why: readonly string[]
  principles: readonly Card[]
  /** The same moment with the usual tools, and here. */
  moments: readonly { title: string; before: string; after: string }[]
  themes: readonly Theme[]
  walkthroughs: readonly Walkthrough[]
  links: readonly Link[]
  people: readonly Card[]
  safeguards: readonly string[]
  next: readonly { title: string; status: Build; text: string }[]
  faq: readonly { q: string; a: string }[]
}

export const way = (title: string, status: Build, text: string, points: readonly string[]): Way => ({ title, status, text, points })
export const theme = (id: string, title: string, lead: string, ways: readonly Way[]): Theme => ({ id, title, lead, ways })
export const walk = (title: string, lead: string, steps: readonly (readonly [string, string])[]): Walkthrough => ({ title, lead, steps: steps.map(([t, text]) => ({ title: t, text })) })
export const links = (rows: readonly (readonly [string, string, string, string])[]): readonly Link[] => rows.map(([w, crosses, how, never]) => ({ with: w, crosses, how, never }))
export const next = (rows: readonly (readonly [string, Build, string])[]): CollabPlan['next'] => rows.map(([title, status, text]) => ({ title, status, text }))
