import type { ContextSelection } from '../context/contextModel'
import { TREND_WINDOWS } from '../widgets/logic/trendWindow'

/**
 * What the screen is set to, sent with a question so Winston can say which slice it answered for (docs/winston-context-plan.md, W1). Codes and numbers only; the server checks them against
 * its own lists and refuses anything else. Framework-free.
 */
export interface ViewContext { termType?: string; comparison?: string; trendMonths?: number }

const TERMS = ['FALL', 'SPRING', 'SUMMER', 'WINTER']

export function viewContext(selection: Pick<ContextSelection, 'termType' | 'comparison'> | null | undefined, trendMonths: number | null): ViewContext | undefined {
  const termType = selection && TERMS.includes(selection.termType) ? selection.termType : undefined
  const comparison = selection?.comparison
  const trend = trendMonths !== null && (TREND_WINDOWS as readonly number[]).includes(trendMonths) ? trendMonths : undefined
  const view: ViewContext = { ...(termType ? { termType } : {}), ...(comparison ? { comparison } : {}), ...(trend ? { trendMonths: trend } : {}) }
  return Object.keys(view).length ? view : undefined
}

const word = (s: string) => s.charAt(0) + s.slice(1).toLowerCase()

/** The same sentence the server puts in the turn, shown to the person: "Fall term, compared with the same point last year, trend charts show 24 months". */
export function describeView(view: ViewContext | undefined): string | null {
  if (!view) return null
  const parts: string[] = []
  if (view.termType) parts.push(`${word(view.termType)} term`)
  if (view.comparison) parts.push(view.comparison === 'NONE' ? 'no comparison' : 'compared with the same point last year')
  if (view.trendMonths) parts.push(`trend charts show ${view.trendMonths} months`)
  return parts.length ? parts.join(', ') : null
}
