import type { NextItem, NextPlan } from '../next'
import type { Band, ConstituentOverviewWords, Item, ProductPageData } from './types'

/** Short builders for the words of the five proposed apps. Nothing of these apps works yet, so an item is Preview (a placeholder page shows it) or Planned (deferred). */
export const v = (title: string, text: string): Item => ({ title, text, status: 'Preview' })
export const later = (title: string, text: string): Item => ({ title, text, status: 'Planned' })
export const tiles = (id: string, title: string, lead: string, items: readonly Item[], tone?: 'warm'): Band => ({ id, title, lead, items, ...(tone ? { tone } : {}) })
export const list = (id: string, title: string, lead: string, items: readonly string[], tone?: 'warm'): Band => ({ id, title, lead, list: items, ...(tone ? { tone } : {}) })
export const steps = (id: string, title: string, lead: string, items: readonly (readonly [string, string])[], tone?: 'warm'): Band => ({ id, title, lead, steps: items.map(([t, text]) => ({ title: t, text })), ...(tone ? { tone } : {}) })
export const table = (id: string, title: string, lead: string, caption: string, head: readonly string[], rows: readonly (readonly string[])[], tone?: 'warm'): Band => ({ id, title, lead, table: { caption, head, rows }, ...(tone ? { tone } : {}) })

export const proposed = (title: string, text: string, missing = 'Nothing of it exists yet.'): NextItem => ({ title, text, status: 'Proposed', today: '', missing })
export const partly = (title: string, text: string, today: string, missing: string): NextItem => ({ title, text, status: 'Partly built', today, missing })

export interface ExtendedAbout {
  technical: { audienceNote: string; trust: readonly string[] }
  overview: ConstituentOverviewWords
  pages: readonly ProductPageData[]
  next: NextPlan
}
