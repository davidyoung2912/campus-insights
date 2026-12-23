/** The pictures of Resident communications (docs/visual-pages-plan.md, VI6). Each says only what its response said. */
import type { ResidentCommsData } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'
import { answerText, phaseLabel, rateText } from './commsModel'

/** The most columns and bars drawn. Starting values, untuned. */
export const PHASE_CELLS = 36
export const OPEN_BARS = 8

/** Open items by property and lease phase, one column for each line the server sent. */
export function phaseTerrain(lines: ResidentCommsData['byPhase']): PictureData {
  return {
    kind: 'terrain', title: 'Open items by property and phase',
    marks: lines.slice(0, PHASE_CELLS).map((l) => ({
      id: `${l.propertyName}-${l.stageCode}`, label: `${l.propertyName ?? ''}, ${phaseLabel(l.stageCode)}`, group: l.propertyName ?? '', lane: phaseLabel(l.stageCode),
      value: l.open, valueText: String(l.open),
      detail: [`Overdue: ${l.overdue}`, `Disputed: ${l.disputed}`, `Acknowledged: ${rateText(l.acknowledgementRatePercent)}`, `Answer time: ${answerText(l.answerDays)}`],
    })),
  }
}

/** The longest-open requests, by the server's days open. */
export function openAgeBars(items: ResidentCommsData['oldestOpen']): PictureData {
  return {
    kind: 'bars', title: `Days open, the oldest ${OPEN_BARS}`,
    marks: [...items].sort((a, b) => b.daysOpen - a.daysOpen).slice(0, OPEN_BARS).map((o) => ({
      id: o.touchpointId, label: `${o.title}, ${o.unitCode}`, value: o.daysOpen, valueText: `${o.daysOpen} days`,
      ...(o.daysOverdue != null ? { state: 'bad' as const, stateText: `${o.daysOverdue} days late` } : {}),
    })),
  }
}
