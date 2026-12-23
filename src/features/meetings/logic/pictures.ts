/** The pictures of Meeting packs (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import type { MeetingPackData } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'
import { cadenceText } from './meetingsModel'

export function meetingDial(packs: readonly MeetingPackData[]): PictureData {
  return {
    kind: 'dial', title: 'Next meetings round the year',
    marks: packs.filter((p) => p.isActive).map((p) => ({ id: p.packId, label: p.title, date: p.nextMeetingDate.slice(0, 10), stateText: cadenceText(p.cadenceCode), state: 'next' })),
  }
}

export function agendaRing(items: MeetingPackData['items'], covered: readonly number[]): PictureData {
  return {
    kind: 'ring', title: 'Agenda covered',
    marks: items.map((i) => {
      const done = covered.includes(i.position)
      return { id: String(i.position), label: i.title, state: done ? 'done' : 'later', stateText: done ? 'Covered' : 'Not yet' }
    }),
  }
}
