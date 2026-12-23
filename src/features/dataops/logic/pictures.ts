import type { DataHealthData, PipelineRunData } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { formatRows, statusView } from './dataOpsModel'

/** Load runs drawn, the latest ones; the table has the rest. A starting value, untuned. */
export const RUNS_DRAWN = 10

const RUN_STATE: Readonly<Record<PipelineRunData['statusCode'], MarkState>> = { SUCCEEDED: 'done', PARTIAL: 'watch', FAILED: 'bad', RUNNING: 'current' }

/** The latest load runs against their dates, oldest at the top (docs/visual-pages-plan.md, VI3). */
export function runsPicture(runs: readonly PipelineRunData[]): PictureData {
  const latest = [...runs].sort((a, b) => b.startedAtUtc.localeCompare(a.startedAtUtc)).slice(0, RUNS_DRAWN).reverse()
  return {
    kind: 'river', title: `The latest load runs, up to ${RUNS_DRAWN}`,
    marks: latest.map((r): Mark => ({
      id: `${r.pipelineCode}-${r.startedAtUtc}`, label: r.pipelineCode, date: r.startedAtUtc.slice(0, 10),
      ...(r.completedAtUtc ? { end: r.completedAtUtc.slice(0, 10) } : {}),
      state: RUN_STATE[r.statusCode], stateText: statusView(r.statusCode).label,
      detail: [`Rows read ${formatRows(r.rowsRead)}, written ${formatRows(r.rowsWritten)}, rejected ${formatRows(r.rowsRejected)}`],
    })),
  }
}

/** Failing quality rules out of all rules, and the latest run's rejected rows out of those read. Both counts are the server's. */
export function qualityPicture(d: DataHealthData): PictureData {
  const gauge = (id: string, label: string, value: number, valueText: string, target: number, targetText: string): Mark => ({
    id, label, value, valueText, target, targetText,
    ...(value > 0 ? { state: 'bad' as const, stateText: 'Attention' } : { state: 'good' as const, stateText: 'None' }),
  })
  const run = d.latestRun
  return {
    kind: 'gauge', title: 'Quality rules failing and rows rejected', limitWord: 'out of',
    marks: [
      ...(d.qualityRules > 0 ? [gauge('rules', 'Quality rules failing', d.qualityFailures, `${d.qualityFailures} failing`, d.qualityRules, `${d.qualityRules} rules`)] : []),
      ...(run && run.rowsRead > 0 ? [gauge('rejected', `Rows rejected in the latest run of ${run.pipelineCode}`, run.rowsRejected, `${formatRows(run.rowsRejected)} rejected`, run.rowsRead, `${formatRows(run.rowsRead)} read`)] : []),
    ],
  }
}
