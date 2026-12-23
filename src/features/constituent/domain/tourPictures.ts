import type { TourDay } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { SHOW_ME_MAX, type Point } from '../../../shared/visual/logic/showMe'

/** The tour coordinator's day as lanes by host and capacity bars (docs/visual-pages-plan.md, VP1). Times, states and counts are the server's. */

export const tourRowId = (id: string) => `tour-${id}`

export const NO_HOST = 'No host'

/** "14:30" as minutes after midnight; anything else has no place on the track. */
export function minutesOf(time: string): number | undefined {
  const m = /^(\d{1,2}):(\d{2})/.exec(time)
  return m ? Number(m[1]) * 60 + Number(m[2]) : undefined
}

const STATE: Readonly<Record<string, MarkState>> = { ATTENDED: 'done', BOOKED: 'next', NO_SHOW: 'bad', CANCELLED: 'later' }

export function tourLanesPicture(day: Pick<TourDay, 'tours' | 'capacity' | 'dayLabel'>): PictureData {
  // A tour carries its time as words; the start to place it comes from the capacity row for the same property and time.
  const startOf = (propertyId: string, timeLabel: string) => {
    const slot = day.capacity.find((c) => c.propertyId === propertyId && c.timeLabel === timeLabel)
    return slot ? minutesOf(slot.startTime) : undefined
  }
  return {
    kind: 'lanes', title: `Tours by host, ${day.dayLabel}`,
    marks: day.tours.map((t): Mark => {
      const start = startOf(t.propertyId, t.timeLabel)
      return {
        id: t.id, row: tourRowId(t.id), label: t.givenName, lane: t.hostName ?? NO_HOST, time: t.timeLabel,
        ...(start === undefined ? {} : { start }),
        state: t.arrivedAtUtc && t.status === 'BOOKED' ? 'current' : STATE[t.status] ?? 'watch',
        stateText: t.arrivedAtUtc && t.status === 'BOOKED' ? 'Checked in' : t.statusLabel,
        detail: [t.propertyName, `Party of ${t.partySize}`, ...t.flags],
      }
    }),
  }
}

export function capacityPicture(day: Pick<TourDay, 'capacity'>): PictureData {
  return {
    kind: 'bars', title: 'Booked against capacity',
    marks: day.capacity.map((c): Mark => ({
      id: `${c.propertyId}-${c.startTime}`, label: `${c.timeLabel}, ${c.propertyName}`, value: c.booked, target: c.capacity,
      valueText: `${c.booked} of ${c.capacity} booked`, state: c.booked >= c.capacity ? 'watch' : 'neutral', stateText: c.booked >= c.capacity ? 'Full' : '',
      ...(c.hostName ? { detail: [c.hostName] } : {}),
    })),
  }
}

export function tourPoints(data: PictureData): Point[] {
  const of = (test: (m: Mark) => boolean, words: (m: Mark) => string) => data.marks.filter(test).map((m) => ({ markId: m.id, text: words(m) }))
  return [
    ...of((m) => m.lane === NO_HOST && m.state === 'next', (m) => `${m.label} at ${m.time} has no host.`),
    ...of((m) => m.state === 'current', (m) => `${m.label} has checked in for ${m.time}.`),
    ...of((m) => m.lane !== NO_HOST && m.state === 'next', (m) => `Next: ${m.label} at ${m.time}, with ${m.lane}.`),
  ].slice(0, SHOW_ME_MAX)
}
