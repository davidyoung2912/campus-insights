/** Widths, fractions and packing. These are presentation only: the figures shown are the server's own words. */

/** A share of the width given to a part whose value is hidden, so its size says nothing about the value. */
export const HIDDEN_SHARE = 0.12
/** The narrowest a non-zero part is drawn, so it can still be seen and tapped. */
export const MIN_SHARE = 0.04

/** Widths (summing to 1) of a split bar's parts. A hidden part has a fixed width that does not depend on its value. */
export function splitShares(parts: readonly { value?: number | null; hidden?: boolean }[]): number[] {
  const hiddenTotal = Math.min(0.6, parts.filter((p) => p.hidden).length * HIDDEN_SHARE)
  const hiddenEach = hiddenTotal / Math.max(1, parts.filter((p) => p.hidden).length)
  const shown = parts.map((p) => (p.hidden ? 0 : Math.max(0, p.value ?? 0)))
  const sum = shown.reduce((a, b) => a + b, 0)
  const floored = shown.map((v) => (v > 0 && sum > 0 ? Math.max(MIN_SHARE, v / sum) : 0))
  const flooredSum = floored.reduce((a, b) => a + b, 0)
  return parts.map((p, i) => (p.hidden ? hiddenEach : flooredSum > 0 ? (floored[i]! / flooredSum) * (1 - hiddenTotal) : 0))
}

/** A bar scale that always starts at zero: the largest of the values, targets and the server's limit is the full width. */
export function barScale(marks: readonly { value?: number | null; target?: number | null; hidden?: boolean }[], limit?: number): (v: number | null | undefined) => number {
  const all = marks.filter((m) => !m.hidden).flatMap((m) => [m.value, m.target]).concat(limit).filter((v): v is number => typeof v === 'number' && Number.isFinite(v))
  const max = Math.max(0, ...all)
  return (v) => (typeof v === 'number' && max > 0 ? Math.min(1, Math.max(0, v / max)) : 0)
}

/** How much of a ring is filled: done marks over the server's total, or over the marks listed. */
export function ringFraction(marks: readonly { state?: string }[], limit?: number): number {
  const total = limit ?? marks.length
  return total > 0 ? Math.min(1, marks.filter((m) => m.state === 'done' || m.state === 'good').length / total) : 0
}

/** Greedy lane packing: the row for each interval so that none in a row overlap. Touching ends do not overlap. */
/** A timeline label is at most this share of the line (`.vis-rail__mark` in visuals.css holds the same number). */
export const RAIL_LABEL = 0.4

/** Where a timeline label sits, in thousandths of the line. One past `RAIL_FLIP` runs back from its date, so it cannot leave the line on the right. */
export const RAIL_FLIP = 0.6
export function railExtent(at: number): { from: number; to: number } {
  const start = at > RAIL_FLIP ? at - RAIL_LABEL : at
  return { from: Math.round(start * 1000), to: Math.round((start + RAIL_LABEL) * 1000) }
}

/** Roughly how wide a letter of the small picture text is, in the drawing's units, with the space wanted between words (starting values, untuned). */
const LETTER = 5.8
const WORD_GAP = 6

/** Words under points, centred on each: where each sits so it stays inside the drawing, and the row that keeps it off its neighbours. */
export function placeNames(names: readonly { x: number; text: string }[], width: number): { x: number; row: number }[] {
  const spans = names.map(({ x, text }) => {
    const half = (text.length * LETTER) / 2
    const centre = Math.min(Math.max(x, half), width - half)
    return { centre, from: centre - half, to: centre + half + WORD_GAP }
  })
  const rows = packLanes(spans)
  return spans.map((s, i) => ({ x: s.centre, row: rows[i]! }))
}

export function packLanes(intervals: readonly { from: number; to: number }[]): number[] {
  const order = intervals.map((_, i) => i).sort((a, b) => intervals[a]!.from - intervals[b]!.from || a - b)
  const ends: number[] = []
  const out = new Array<number>(intervals.length).fill(0)
  for (const i of order) {
    let row = ends.findIndex((end) => end <= intervals[i]!.from)
    if (row < 0) { row = ends.length; ends.push(0) }
    ends[row] = Math.max(intervals[i]!.to, intervals[i]!.from + 1)
    out[i] = row
  }
  return out
}

/** Groups in the order first seen. */
export function groupBy<T>(items: readonly T[], key: (t: T) => string): [string, T[]][] {
  const out = new Map<string, T[]>()
  for (const it of items) {
    const k = key(it)
    const list = out.get(k)
    if (list) list.push(it)
    else out.set(k, [it])
  }
  return [...out]
}

/** An angle in degrees, clockwise from the top, for a position 0 to 1 round a dial. */
export const dialAngle = (fraction: number): number => fraction * 360

export function onCircle(cx: number, cy: number, r: number, degrees: number): { x: number; y: number } {
  const a = ((degrees - 90) * Math.PI) / 180
  return { x: round(cx + r * Math.cos(a)), y: round(cy + r * Math.sin(a)) }
}

/** An SVG arc path from one angle to a later one (under a full turn). */
export function arcPath(cx: number, cy: number, r: number, from: number, to: number): string {
  const a = onCircle(cx, cy, r, from)
  const b = onCircle(cx, cy, r, Math.min(to, from + 359.9))
  return `M ${a.x} ${a.y} A ${r} ${r} 0 ${to - from > 180 ? 1 : 0} 1 ${b.x} ${b.y}`
}

/** The column of each item in a flow: one past the furthest item that leads to it. A loop is cut where it closes. */
export function flowLevels(items: readonly { id: string; to?: readonly string[] }[]): Map<string, number> {
  const level = new Map(items.map((i) => [i.id, 0]))
  // Longest path by relaxation: at most one pass per item, so a loop cannot run for ever.
  for (let pass = 1; pass < items.length; pass++) {
    let moved = false
    for (const item of items) {
      for (const to of item.to ?? []) {
        const next = level.get(item.id)! + 1
        if (level.has(to) && level.get(to)! < next && next < items.length) { level.set(to, next); moved = true }
      }
    }
    if (!moved) break
  }
  return level
}

export const round = (v: number): number => Math.round(v * 100) / 100
export const percent = (fraction: number): string => `${round(fraction * 100)}%`

/** Words broken into lines of at most `max` characters, for SVG text, which does not wrap. A longer single word keeps its own line. */
export function wrapWords(text: string, max: number): string[] {
  const lines: string[] = []
  for (const word of text.split(' ')) {
    const last = lines.length - 1
    if (last >= 0 && lines[last].length + 1 + word.length <= max) lines[last] += ` ${word}`
    else lines.push(word)
  }
  return lines
}
