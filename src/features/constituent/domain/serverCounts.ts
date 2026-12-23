import type { Mark } from '../../../shared/visual/logic/model'

/** A count the server wrote as text: a number draws a bar, anything else ("Fewer than 5") is hatched and never worked out. */
export const countMark = (id: string, label: string, count: string): Mark => {
  const shown = /^\d+$/.test(count)
  return { id, label, value: shown ? Number(count) : null, valueText: count, hidden: !shown }
}
