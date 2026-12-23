import type { TourDay, TourDayProperty, TourDayTour } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { tourRowId } from './tourPictures'

/** The tour coordinator's pages beyond the roster as pictures (docs/visual-pages-plan.md, VP8). States, words and counts are the server's; the roster's own are in tourPictures.ts. */

export const propertyRowId = (propertyId: string) => `tour-property-${propertyId}`
export const stopRowId = (propertyId: string, n: number) => `tour-stop-${propertyId}-${n}`
export const exceptionRowId = (id: string) => `tour-exception-${id}`

const dayOf = (utc: string) => utc.slice(0, 10)
const tourName = (t: TourDayTour) => `${t.timeLabel}, ${t.givenName}`

export function arrivalRingPicture(tours: readonly TourDayTour[]): PictureData {
  return {
    kind: 'ring', title: 'Arrived of booked',
    marks: tours.filter((t) => t.status !== 'CANCELLED').map((t): Mark => ({
      id: t.id, label: tourName(t), state: t.arrivedAtUtc ? 'done' : 'later', stateText: t.arrivedAtUtc ? 'Arrived' : 'Not arrived', row: tourRowId(t.id),
    })),
  }
}

/** The approved stops in order. A closed one says so; this is a route, not a map. */
export function routeJourneyPicture(property: TourDayProperty): PictureData {
  return {
    kind: 'journey', title: `Tour route, ${property.name}`,
    marks: property.stops.filter((s) => s.kind === 'STOP').map((s, i): Mark => ({
      id: String(i), label: `${i + 1}. ${s.name}`, state: s.closed ? 'bad' : 'neutral', stateText: s.closed ? 'Closed' : '', row: stopRowId(property.propertyId, i),
      detail: s.closed && s.alternative ? [s.alternative] : [],
    })),
  }
}

export function eligibilityTilesPicture(tours: readonly TourDayTour[]): PictureData {
  return {
    kind: 'tiles', title: 'Eligibility checks',
    marks: tours.flatMap((t) => t.eligibility.map((e): Mark => ({
      id: `${t.id}-${e.code}`, group: tourName(t), label: e.label, state: e.passed ? 'good' : 'bad', stateText: e.passed ? 'Passed' : 'Not passed', row: tourRowId(t.id),
    }))),
  }
}

export function entryTimelinePicture(tours: readonly TourDayTour[]): PictureData {
  return {
    kind: 'timeline', title: 'Entry events',
    marks: tours.flatMap((t) => (t.credential?.events ?? []).map((e, i): Mark => ({
      id: `${t.id}-${i}`, label: `${e.label}, ${t.givenName}`, date: dayOf(e.atUtc), state: 'neutral', stateText: e.resource, row: tourRowId(t.id),
    }))),
  }
}

/** Only for a property that was checked: an unchecked item is not a passed one. The server names failed items by their labels. */
export function readinessRingPicture(property: TourDayProperty, items: TourDay['readinessItems']): PictureData {
  const r = property.readiness
  return {
    kind: 'ring', title: `Readiness, ${property.name}`,
    marks: !r ? [] : items.map((i): Mark => {
      const failed = r.failed.includes(i.label)
      return { id: i.code, label: i.label, state: failed ? 'bad' : 'done', stateText: failed ? 'Failed' : 'Passed', row: propertyRowId(property.propertyId) }
    }),
  }
}

/** One equal part for each tour that was not cancelled. */
export function outcomeSplitPicture(tours: readonly TourDayTour[]): PictureData {
  const state = (s: string): MarkState => (s === 'ATTENDED' ? 'done' : s === 'NO_SHOW' ? 'bad' : 'later')
  return {
    kind: 'split', title: 'Attended and not',
    marks: tours.filter((t) => t.status !== 'CANCELLED').sort((a, b) => a.status.localeCompare(b.status)).map((t): Mark => ({
      id: t.id, label: tourName(t), value: 1, valueText: t.statusLabel, state: state(t.status), stateText: t.statusLabel, row: tourRowId(t.id),
    })),
  }
}

export function messageTimelinePicture(tours: readonly TourDayTour[], title: string): PictureData {
  return {
    kind: 'timeline', title,
    marks: tours.flatMap((t) => t.messages.map((m, i): Mark => ({
      id: `${t.id}-${i}`, label: `${m.kindLabel}, ${t.givenName}`, date: dayOf(m.atUtc), state: 'done', stateText: m.delivery, row: tourRowId(t.id),
    }))),
  }
}

export function exceptionSplitPicture(exceptions: TourDay['exceptions']): PictureData {
  return {
    kind: 'split', title: 'Open and closed',
    marks: [...exceptions].sort((a, b) => Number(b.open) - Number(a.open)).map((x): Mark => ({
      id: x.id, label: x.givenName, value: 1, valueText: x.open ? 'Open' : 'Closed', state: x.open ? 'watch' : 'done', stateText: x.open ? 'Open' : 'Closed', row: exceptionRowId(x.id), detail: [x.reasonLabel],
    })),
  }
}

/** The server's four outcome counts. "Moved" overlaps them, so it stays in the list; a part of none is not drawn. */
export function closeoutSplitPicture(property: TourDayProperty): PictureData {
  const c = property.closeout
  const parts: readonly (readonly [string, string, number, MarkState])[] = [
    ['attended', 'Took place', c.attended, 'done'], ['noShow', 'Not attended', c.noShow, 'bad'], ['cancelled', 'Cancelled', c.cancelled, 'later'], ['unrecorded', 'Without an outcome', c.unrecorded, 'watch'],
  ]
  return {
    kind: 'split', title: `The day's outcomes, ${property.name}`,
    marks: parts.filter(([, , n]) => n > 0).map(([id, label, n, state]): Mark => ({ id, label, value: n, valueText: String(n), state, row: propertyRowId(property.propertyId) })),
  }
}
