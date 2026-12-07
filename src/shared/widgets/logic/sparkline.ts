/** Sparkline geometry from a card's recent history. A null value breaks the line (a gap, never zero). Pure. */
import { isNumber } from './format'

export interface Spark { path: string; last: { x: number; y: number } | null; first: number | null; latest: number | null; points: number }

export function sparkline(values: readonly (number | null | undefined)[], width: number, height: number, pad = 3): Spark | null {
  const nums = values.filter(isNumber)
  if (nums.length < 2) return null
  const lo = Math.min(...nums), hi = Math.max(...nums)
  const span = hi - lo || 1
  const step = (width - pad * 2) / Math.max(1, values.length - 1)
  let path = '', pen = false
  let last: Spark['last'] = null
  values.forEach((v, i) => {
    if (!isNumber(v)) { pen = false; return }
    const x = Math.round((pad + step * i) * 10) / 10
    const y = Math.round((pad + (height - pad * 2) * (1 - (v - lo) / span)) * 10) / 10
    path += `${pen ? 'L' : 'M'}${x} ${y}`
    pen = true
    last = { x, y }
  })
  return { path, last, first: nums[0], latest: nums[nums.length - 1], points: values.length }
}
