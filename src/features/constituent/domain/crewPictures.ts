import type { CrewBatchData } from '../../../shared/api/types'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'
import { SHOW_ME_MAX, type Point } from '../../../shared/visual/logic/showMe'

/** Campus Crew's schedule as a turn board: one tile per unit, one row per building floor (docs/visual-pages-plan.md, VP1). The unit states are the server's. */

export const unitRowId = (batchId: string, turnId: string) => `crew-unit-${batchId}-${turnId}`

export function turnBoardPicture(batches: readonly CrewBatchData[], asOfDate: string): PictureData {
  const marks = batches.flatMap((b) => b.units.map((u): Mark => {
    const past = u.state === 'PENDING' && b.workDate < asOfDate
    return {
      id: `${b.id}:${u.turnId}`, row: unitRowId(b.id, u.turnId), label: u.unitCode,
      group: `${b.propertyName} ${b.buildingCode}, floor ${b.floorNumber}`,
      state: u.state === 'DONE' ? 'done' : u.state === 'REWORK' ? 'bad' : past ? 'watch' : b.workDate === asOfDate ? 'current' : 'later',
      stateText: past ? 'Past its day' : u.stateLabel,
      detail: [b.phaseTitle, u.readinessLabel, ...(u.reasonTitle ? [u.reasonTitle] : [])],
    }
  }))
  // Rows read in building and floor order, whatever order the batches came in.
  marks.sort((a, b) => a.group!.localeCompare(b.group!, 'en', { numeric: true }) || a.label.localeCompare(b.label, 'en', { numeric: true }))
  return { kind: 'tiles', title: 'Turn board', today: asOfDate, marks }
}

/** Rework first, then units past their day, then today's. */
export function turnBoardPoints(data: PictureData): Point[] {
  const of = (state: Mark['state'], words: (m: Mark) => string) => data.marks.filter((m) => m.state === state).map((m) => ({ markId: m.id, text: words(m) }))
  return [
    ...of('bad', (m) => `Unit ${m.label} was sent back for rework.`),
    ...of('watch', (m) => `Unit ${m.label} is past its day.`),
    ...of('current', (m) => `Unit ${m.label} is planned for today.`),
  ].slice(0, SHOW_ME_MAX)
}
