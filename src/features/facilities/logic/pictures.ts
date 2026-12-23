import type { CrewBatchData, CrewBatchesPropertyData, CrewReviewQueueData } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { placeText } from './crewReview'
import { batchTitle, progressText } from './turnCrews'

/** Gauges drawn for jobs waiting; the list below has every job. A starting value, untuned. */
export const CHECKLIST_GAUGES = 8

const BATCH_STATE: Readonly<Record<CrewBatchData['state'], MarkState>> = { COMPLETE: 'done', REWORK: 'bad', LATE: 'bad', TODAY: 'current', PLANNED: 'next' }

/** Checklist done of total for each job waiting for review (docs/visual-pages-plan.md, VI3). A job with no checklist is not drawn. */
export function checklistPicture(d: CrewReviewQueueData): PictureData {
  return {
    kind: 'gauge', title: `Checklist items done on jobs waiting, up to ${CHECKLIST_GAUGES}`, limitWord: 'total',
    marks: d.awaiting.filter((j) => j.checklistTotal > 0).slice(0, CHECKLIST_GAUGES).map((j): Mark => ({
      id: j.jobId, label: `${j.workOrderCode}, ${placeText(j)}`,
      value: j.checklistDone, valueText: `${j.checklistDone} done`, target: j.checklistTotal, targetText: String(j.checklistTotal),
      ...(j.checklistDone >= j.checklistTotal ? { state: 'done' as const, stateText: 'All items done' } : { state: 'watch' as const, stateText: 'Items left' }),
      row: `crew-job-${j.jobId}`,
    })),
  }
}

/** Crew batches on their work dates. The server sends no times, so this is a calendar and not a day view. */
export function crewDayPicture(d: CrewBatchesPropertyData): PictureData {
  return {
    kind: 'calendar', title: 'Turn crews by work date', today: d.asOfDate,
    marks: d.batches.map((b): Mark => ({
      id: b.id, label: batchTitle(b), date: b.workDate, state: BATCH_STATE[b.state], stateText: b.stateLabel,
      detail: [b.companyName, progressText(b)], row: `crew-batch-${b.id}`,
    })),
  }
}
