import type { Inbox, InboxRow } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'

/**
 * The team Home inbox as lanes (docs/visual-pages-plan.md, VP11). The oldest sits at the top of each lane. Every date, state, word and figure is the server's: nothing is counted or added here.
 */

export const INBOX_CARDS = 6
export const inboxRowId = (source: string, row: string) => `team-inbox-${source}-${row}`

const LANES: readonly [keyof Inbox, string, MarkState][] = [['needsMe', 'Needs me', 'current'], ['waiting', 'Waiting on others', 'watch'], ['comingUp', 'Coming up', 'next'], ['info', 'Finished or returned', 'done']]

export function inboxLanesPicture(inbox: Inbox): PictureData {
  return {
    kind: 'swimlanes', title: `Your inbox, oldest first, up to ${INBOX_CARDS} in each lane`,
    marks: LANES.flatMap(([field, lane, state]) => [...(inbox[field] as InboxRow[])].sort((a, b) => a.sinceUtc.localeCompare(b.sinceUtc)).slice(0, INBOX_CARDS).map((r): Mark => ({
      id: `${r.sourceCode}:${r.rowId}`, label: r.title, lane, state, stateText: '', date: r.sinceUtc.slice(0, 10), detail: [r.reason, ...(r.place ? [r.place] : [])], row: inboxRowId(r.sourceCode, String(r.rowId)),
    }))),
  }
}
