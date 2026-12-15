import type { CrewMeasureData, CrewScorecardData } from '../shared/api/types'

/**
 * The words for Campus Crew measures (CRW6). The numbers, the ratios of sums and UNAVAILABLE come from the server (Metrics/CrewPerformance.cs); this only says them plainly. A measure with
 * nothing to divide shows "No data", never 0, and nothing here calls a figure good or bad.
 */

export function measureValue(m: Pick<CrewMeasureData, 'value' | 'unit' | 'status'>): string {
  if (m.status !== 'AVAILABLE' || m.value === null) return 'No data'
  return m.unit === 'hours' ? `${m.value} ${m.value === 1 ? 'hour' : 'hours'}` : `${m.value}%`
}

/** The counts behind a figure, for a reader who wants to check it. */
export function measureCounts(m: Pick<CrewMeasureData, 'numerator' | 'denominator' | 'unit'>): string {
  if (m.denominator === 0) return 'Nothing to measure yet.'
  return m.unit === 'hours' ? `Over ${m.denominator} accepted ${m.denominator === 1 ? 'job' : 'jobs'}.` : `${m.numerator} of ${m.denominator}.`
}

export const scorecardHeading = (c: Pick<CrewScorecardData, 'companyName' | 'jobs'>): string => `${c.companyName} (${c.jobs} ${c.jobs === 1 ? 'job' : 'jobs'})`

export const smallSampleNote = 'Few jobs so far, so these figures are shown but not compared.'

/** One sentence for the top of the view. */
export function performanceSummary(d: { overall: Pick<CrewScorecardData, 'jobs'>; windowDays: number }): string {
  if (d.overall.jobs === 0) return `No jobs were offered in the last ${d.windowDays} days.`
  return `${d.overall.jobs} ${d.overall.jobs === 1 ? 'job' : 'jobs'} offered in the last ${d.windowDays} days.`
}
