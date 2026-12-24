/**
 * Scheduling a saved analysis: the report definition that names it, and what stops it being scheduled. The server applies the same rules on every save
 * and every run.
 */
import type { ReportDefinition } from '../../../shared/api/types'

/** A chosen end date does not move, so every run would cover the same period. */
export const hasFixedPeriod = (address: string | null | undefined): boolean => new URLSearchParams(address ?? '').has('to')

export function definitionFor(analysisId: string, confirmedFixed: boolean): Record<string, unknown> {
  return { dashboard: 'datascope', widget: 'analysis', filters: { analysisId, ...(confirmedFixed && { fixedPeriod: 'CONFIRMED' }) } }
}

const filtersOf = (r: ReportDefinition): Record<string, unknown> =>
  ((r.definition as { filters?: Record<string, unknown> } | undefined)?.filters ?? {})

/** The person's report over this analysis, where there is one. */
export const reportFor = (reports: readonly ReportDefinition[], analysisId: string): ReportDefinition | undefined =>
  reports.find((r) => (r.definition as { dashboard?: string } | undefined)?.dashboard === 'datascope' && filtersOf(r).analysisId === analysisId)

/** Whether a kept report already says its repeated dates are meant. */
export const isConfirmed = (report: ReportDefinition): boolean => filtersOf(report).fixedPeriod === 'CONFIRMED'
