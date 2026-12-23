/**
 * Design thoughts for later: how Collaboration and DataScope could grow, for Campus One and for each app. Nothing here is built or promised, and the page says so.
 * Drawn by about/ui/FutureBands.tsx; checked by src/gates/aboutDataScope.test.ts.
 */
export type Horizon = 'NEXT' | 'LATER' | 'BEYOND'

export interface Idea {
  horizon: Horizon
  title: string
  /** How it would work. */
  design: string
  /** What it would do for the people in the app. */
  helps: string
  /** What must be decided or true first. */
  first: string
}

export interface Future { lead: string; ideas: readonly Idea[] }

export const future = (lead: string, rows: readonly (readonly [Horizon, string, string, string, string])[]): Future => ({ lead, ideas: rows.map(([horizon, title, design, helps, first]) => ({ horizon, title, design, helps, first })) })
