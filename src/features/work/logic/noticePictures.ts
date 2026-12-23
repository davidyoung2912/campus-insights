/** The pictures of Notices and cover (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import type { CoverData } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'

/** Quiet hours on a 24-hour ring. Drawn only with both ends set. */
export function quietDial(start: number | null | undefined, finish: number | null | undefined, startText: string, finishText: string): PictureData {
  return {
    kind: 'dial', title: 'Quiet hours round the day',
    marks: start != null && finish != null ? [{ id: 'quiet', label: 'Quiet hours', start, finish, time: `${startText} to ${finishText}` }] : [],
  }
}

export function coverDial(absences: CoverData['absences']): PictureData {
  return {
    kind: 'dial', title: 'Cover dates round the year',
    marks: absences.map((a) => ({ id: a.absenceId, label: `${a.coverName} covers`, date: a.startDate.slice(0, 10), end: a.endDate.slice(0, 10) })),
  }
}
