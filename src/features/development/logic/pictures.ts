/** The pictures of Projects (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import { GAUGE_ITEMS, numberOf, textOf, type Row } from '../../../domain/pictures'
import type { DevelopmentComparisonData, StageGateData } from '../../../shared/api/types'
import type { MarkState, PictureData } from '../../../shared/visual/logic/model'
import { gateStatusText, slipText } from './comparisonModel'

/** Critical milestones from the baseline date to the forecast or actual one. */
export function milestoneRiver(rows: readonly Row[]): PictureData {
  return {
    kind: 'river', title: `Critical milestones against their baseline, up to ${GAUGE_ITEMS}`,
    marks: rows.slice(0, GAUGE_ITEMS).map((r, i) => {
      const baseline = textOf(r, 'baseline'), forecast = textOf(r, 'forecast'), state = textOf(r, 'state'), slip = numberOf(r, 'slip')
      const [from, to] = forecast < baseline ? [forecast, baseline] : [baseline, forecast]
      return {
        id: `milestone-${i}`, label: `${textOf(r, 'project')}: ${textOf(r, 'milestone')}`, date: from, end: to, stateText: state,
        state: state === 'Overdue' ? 'bad' as const : state === 'Complete' ? 'done' as const : (slip ?? 0) > 0 ? 'watch' as const : 'next' as const,
        valueText: slipText(slip), detail: [`Baseline ${baseline}`, `Forecast or actual ${forecast}`],
      }
    }),
  }
}

/** Each project's forecast finish, placed by date, with its slip as the server worked it out. */
export function slipDots(rows: DevelopmentComparisonData['rows']): PictureData {
  return {
    kind: 'dots', title: `Forecast finish by project, up to ${GAUGE_ITEMS}`,
    marks: rows.filter((r) => r.forecastFinish).slice(0, GAUGE_ITEMS).map((r) => ({
      id: r.projectId, label: r.projectName, date: r.forecastFinish!.slice(0, 10),
      state: (r.finishSlipDays ?? 0) > 0 ? 'watch' : r.isComplete ? 'done' : 'good', stateText: slipText(r.finishSlipDays),
    })),
  }
}

const GATE_STATES: Readonly<Record<string, MarkState>> = { APPROVED: 'done', PENDING: 'current', REJECTED: 'bad', NOT_REQUESTED: 'later' }

export function gateSteps(gates: readonly StageGateData[]): PictureData {
  return {
    kind: 'steps', title: 'Stage gates',
    marks: gates.map((g) => ({ id: g.gateCode, label: g.gateName, state: GATE_STATES[g.statusCode] ?? 'neutral', stateText: gateStatusText(g.statusCode) })),
  }
}
