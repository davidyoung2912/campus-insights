/** The pictures of Ownership (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import { numberOf, textOf, type Row } from '../../../domain/pictures'
import { formatValue } from '../../../shared/widgets/logic/format'
import type { PictureData } from '../../../shared/visual/logic/model'

/** The most vehicles one staircase carries. A starting value, untuned. */
export const VEHICLE_FLIGHTS = 4

const STEPS = [['committed', 'Committed'], ['contributed', 'Contributed'], ['distributed', 'Distributed']] as const

/**
 * Committed, contributed and distributed, one flight per vehicle. Nothing is added across vehicles, and nothing is drawn when the vehicles are in more than one currency: one
 * height scale over two currencies would compare what cannot be compared.
 */
export function vehicleStairs(rows: readonly Row[]): PictureData {
  const held = rows.filter((r) => numberOf(r, 'committed') !== null)
  const oneCurrency = new Set(held.map((r) => textOf(r, 'currency'))).size === 1
  return {
    kind: 'stairs', title: `Capital by vehicle, up to ${VEHICLE_FLIGHTS}`,
    marks: !oneCurrency ? [] : held.slice(0, VEHICLE_FLIGHTS).flatMap((r, i) => STEPS.flatMap(([key, word]) => {
      const value = numberOf(r, key)
      return value === null ? [] : [{ id: `vehicle-${i}-${key}`, label: `${textOf(r, 'vehicle')}: ${word.toLowerCase()}`, lane: word, group: textOf(r, 'vehicle'), value, valueText: formatValue(value, 'CURRENCY') }]
    })),
  }
}
