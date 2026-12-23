import type { Build } from '../next'
import type { Card } from '../agents/types'
import type { Theme, Walkthrough } from '../collaboration/types'

/**
 * The shape of one app's Tools page, as data: what the tool drawer holds for that app, why it is worth opening, and where it could go. Built means the demonstration does it today.
 * The tool names and counts themselves come from catalogue.gen.ts and counts.gen.ts, read from the code. src/gates/aboutTools.test.ts keeps it honest.
 */

/** One kind of person: what they get, and the tools they would reach for, by the exact titles in the app's catalogue. */
export interface Kit { who: string; text: string; tools: readonly string[] }
/** The ways the drawer could grow. Every app's What's Next covers all six. */
export type DirectionKey = 'helper' | 'mycroft' | 'context' | 'action' | 'navigation' | 'interaction'

export interface ToolPlan {
  headline: string
  lead: string
  /** Why the drawer matters for this app, in its own terms. */
  why: readonly string[]
  principles: readonly Card[]
  /** The same moment with the usual tools, and here. */
  moments: readonly { title: string; before: string; after: string }[]
  /** How the drawer behaves in this app: opening it, what it lists first, what a result can do. */
  drawer: readonly Card[]
  themes: readonly Theme[]
  walkthroughs: readonly Walkthrough[]
  kits: readonly Kit[]
  safeguards: readonly string[]
  next: readonly { title: string; status: Build; text: string }[]
  /** Design ideas, never Built: one theme for each direction, its id the DirectionKey. */
  directions: readonly (Theme & { id: DirectionKey })[]
  faq: readonly { q: string; a: string }[]
}

export const kit = (who: string, text: string, tools: readonly string[]): Kit => ({ who, text, tools })
export const card = (title: string, text: string): Card => ({ title, text })
export { way, theme, walk, next } from '../collaboration/types'
