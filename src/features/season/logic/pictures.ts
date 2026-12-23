/** The pictures of the Season page (docs/visual-pages-plan.md, VI6). Each says only what its response said. */
import type { SeasonRunData } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'

/** The weeks of the season, with what was decided for each. */
export function weekTrack(run: SeasonRunData): PictureData {
  return {
    kind: 'steps', title: 'Weeks of the season',
    marks: Array.from({ length: run.totalWeeks }, (_, i) => i + 1).map((week) => {
      const decided = run.decisions.filter((d) => d.weekNo === week)
      return {
        id: String(week), label: `Week ${week}`, state: week < run.weekNo ? 'done' : week === run.weekNo ? 'current' : 'later',
        ...(decided.length ? { valueText: 'Decided', detail: decided.map((d) => `${d.propertyName}: ${d.leverCode.toLowerCase()} to ${d.value}`) } : {}),
      }
    }),
  }
}

/** Each property as it stands: leases against the seeded path, or for a work season the orders cleared of those opened. */
export function propertyBars(run: SeasonRunData, work: boolean, week?: number): PictureData {
  const replay = week !== undefined && week < run.weekNo ? run.weeks?.find((w) => w.weekNo === week) : undefined
  const title = work ? 'Work orders cleared, by property' : 'Leases this season, by property'
  return {
    kind: 'bars', title: replay ? `${title}, to the end of week ${replay.weekNo}` : title, limitWord: work ? 'opened' : 'seeded path',
    marks: (replay?.properties ?? run.properties).map((p) => {
      const value = work ? p.workDone : p.simulatedLeases
      const target = work ? p.workOpened : p.seededLeases
      return { id: p.propertyId, label: p.propertyName, value, valueText: String(value), target, targetText: work ? `${target} opened` : `${target} with no action or shock` }
    }),
  }
}
