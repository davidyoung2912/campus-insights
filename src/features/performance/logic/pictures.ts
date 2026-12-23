import type { InventoryMixData, LeasingFunnelWorkData } from '../../../shared/api/types'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'

/** Performance and property pictures (docs/visual-pages-plan.md, VI1): the waiting work by age, and beds by building. */

export const waitingRowId = (id: string): string => `waiting-${id}`

export function waitingPicture(work: LeasingFunnelWorkData): PictureData {
  const mark = (id: string, lane: string, label: string, date: string, overdue: boolean): Mark => ({
    id, lane, label, date: date.slice(0, 10), row: waitingRowId(id), ...(overdue ? { state: 'bad', stateText: 'Past the response time' } : { state: 'neutral' }),
  })
  return {
    kind: 'swimlanes', title: 'Waiting for a person, oldest first',
    marks: [
      ...work.leads.map((l) => mark(l.leadId, 'New leads', `${l.givenName}, ${l.propertyName}`, l.createdAtUtc, !!l.overdue)),
      ...work.questions.map((q) => mark(q.questionId, 'Questions', `${q.givenName}, ${q.topicLabel}`, q.createdAtUtc, !!q.overdue)),
      ...work.tours.map((t) => mark(t.bookingId, 'Tours with no outcome', `${t.givenName}, ${t.propertyName}`, t.slotDate, false)),
    ],
  }
}

export function buildingPicture(mix: InventoryMixData): PictureData {
  return {
    kind: 'building', title: 'Beds by building: the solid part is leased',
    marks: mix.rows.map((r): Mark => ({
      id: `${r.buildingCode}-${r.floorPlanCode}`, label: r.floorPlanName, group: r.buildingName, value: r.beds, target: r.leasedBeds,
      valueText: `${r.leasedBeds} of ${r.beds} beds leased`,
    })),
  }
}
