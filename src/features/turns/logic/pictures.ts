import type { MaintenanceData, TurnBoardData, TurnMoveOutsData } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { riskLabel, titleWord } from './turnModel'

/** Blocks drawn for each building; the board has every unit. A starting value, untuned. */
export const BUILDING_UNITS = 10
/** Cards drawn in each priority lane; the queue table has the rest. A starting value, untuned. */
export const QUEUE_LANE_CARDS = 8

const RISK_ORDER = ['LATE', 'AT_RISK', 'ON_TRACK', 'READY']
const RISK_STATE: Readonly<Record<string, MarkState>> = { LATE: 'bad', AT_RISK: 'watch', READY: 'done' }
const PRIORITY_ORDER = ['CRITICAL', 'HIGH', 'MEDIUM', 'LOW']
const PRIORITY_STATE: Readonly<Record<string, MarkState>> = { CRITICAL: 'bad', HIGH: 'watch' }

const rank = (order: readonly string[], code: string): number => { const i = order.indexOf(code); return i < 0 ? order.length : i }

/** Units by building and floor, worst first on each floor (docs/visual-pages-plan.md, VI3 and VP13). Every block is the same size: a unit has no size to show. */
const group = (i: TurnBoardData['items'][number]): string => (i.floorNumber === undefined ? `Building ${i.buildingCode}` : `Building ${i.buildingCode}, floor ${i.floorNumber}`)

export function unitPicture(d: TurnBoardData): PictureData {
  const sorted = [...d.items].sort((a, b) => a.buildingCode.localeCompare(b.buildingCode, undefined, { numeric: true }) || (a.floorNumber ?? 0) - (b.floorNumber ?? 0) || rank(RISK_ORDER, a.riskCode) - rank(RISK_ORDER, b.riskCode) || a.moveInDate.localeCompare(b.moveInDate) || a.unitCode.localeCompare(b.unitCode))
  const drawn = new Map<string, number>()
  return {
    kind: 'building', title: `Turn units by building and floor, worst first, up to ${BUILDING_UNITS} on each`,
    marks: sorted.filter((i) => {
      const floor = group(i)
      const n = drawn.get(floor) ?? 0
      drawn.set(floor, n + 1)
      return n < BUILDING_UNITS
    }).map((i): Mark => ({
      id: i.turnId, label: i.unitCode, group: group(i),
      state: RISK_STATE[i.riskCode] ?? 'neutral', stateText: riskLabel(i.riskCode).text,
      detail: [`Move-in ${i.moveInDate}`, `Days to move-in: ${i.daysToMoveIn}`], row: `turn-${i.turnId}`,
    })),
  }
}

/** Booked move-outs on the day the lease ends, with where the keys are. */
export function moveOutPicture(d: TurnMoveOutsData, today: string): PictureData {
  return {
    kind: 'calendar', title: 'Resident move-outs by lease end', today,
    marks: d.items.map((i): Mark => ({
      id: `${i.unitCode}-${i.leaseEnd}`, label: `Unit ${i.unitCode}`, date: i.leaseEnd,
      ...(i.keysReturned ? { state: 'done' as const, stateText: 'Keys returned' }
        : i.keysBookedOn ? { state: 'next' as const, stateText: 'Key return booked' }
          : { state: 'neutral' as const, stateText: 'Key return not booked' }),
    })),
  }
}

/** The triage queue in priority lanes, oldest first. */
export function queuePicture(d: MaintenanceData): PictureData {
  const priorities = [...new Set(d.queue.map((w) => w.priorityCode))].sort((a, b) => rank(PRIORITY_ORDER, a) - rank(PRIORITY_ORDER, b))
  return {
    kind: 'swimlanes', title: `Triage queue by priority, oldest first, up to ${QUEUE_LANE_CARDS} in each`,
    marks: priorities.flatMap((p) => d.queue.filter((w) => w.priorityCode === p).sort((a, b) => b.ageDays - a.ageDays).slice(0, QUEUE_LANE_CARDS).map((w): Mark => ({
      id: w.workOrderId, lane: titleWord(p), label: w.workOrderCode,
      state: PRIORITY_STATE[p] ?? 'neutral', stateText: titleWord(w.statusCode),
      valueText: `${w.ageDays} days`,
      detail: [titleWord(w.categoryCode), ...(w.unitCode ? [`Unit ${w.unitCode}`] : [])],
    }))),
  }
}
