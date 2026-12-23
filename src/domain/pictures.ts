/** What the VI5 mappings of several features share (docs/visual-pages-plan.md). Framework-free. */
import type { DashboardData, ExportJob } from '../shared/api/types'
import type { PictureData } from '../shared/visual/logic/model'

/** The most marks a rail or a set of gauges draws. Starting values, untuned. */
export const RAIL_ITEMS = 10
export const GAUGE_ITEMS = 8

export type Row = Readonly<Record<string, unknown>>

/** The rows of one table widget of a dashboard response; empty when the page does not have it. */
export const tableRows = (data: Pick<DashboardData, 'widgets'> | undefined, key: string): readonly Row[] => data?.widgets.find((w) => w.key === key)?.table?.rows ?? []

export const textOf = (row: Row, key: string): string => (typeof row[key] === 'string' ? (row[key] as string) : '')
export const numberOf = (row: Row, key: string): number | null => (typeof row[key] === 'number' ? (row[key] as number) : null)

/** File jobs by the day they were asked for, newest kept. */
export function jobRail(jobs: readonly ExportJob[], statusWord: (code: string) => string): PictureData {
  return {
    kind: 'rail', title: 'Recent files by the day they were asked for',
    marks: [...jobs].sort((a, b) => b.createdAtUtc.localeCompare(a.createdAtUtc)).slice(0, RAIL_ITEMS).reverse().map((j) => ({
      id: j.jobId, label: `${j.exportType} file`, date: j.createdAtUtc.slice(0, 10), stateText: statusWord(j.status),
      state: j.status === 'FAILED' ? 'bad' : j.status === 'SUCCEEDED' ? 'done' : 'neutral',
    })),
  }
}

/** A phone checklist as a ring: one part for each item, filled when it has an answer. */
export function checklistRing(items: readonly { code: string; label: string }[], answered: (code: string) => boolean): PictureData {
  return {
    kind: 'ring', title: 'Items answered',
    marks: items.map((i) => ({ id: i.code, label: i.label, state: answered(i.code) ? 'done' : 'later', stateText: answered(i.code) ? 'Answered' : 'Not checked' })),
  }
}
