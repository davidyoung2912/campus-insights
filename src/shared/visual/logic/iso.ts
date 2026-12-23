/**
 * The depth engine (docs/adr/019-depth-and-2-5d.md): isometric projection only, so equal values look equal. A block's front-left edge is measured from a zero baseline;
 * the top and side faces are shading. Tilt is three fixed viewing angles, never free rotation. Framework-free.
 */
import { round } from './layout'

export const TILTS = ['left', 'centre', 'right'] as const
export type Tilt = (typeof TILTS)[number]
export const TILT_LABELS: Readonly<Record<Tilt, string>> = { left: 'Left view', centre: 'Front view', right: 'Right view' }

export const tiltStep = (tilt: Tilt, by: -1 | 1): Tilt => TILTS[Math.min(TILTS.length - 1, Math.max(0, TILTS.indexOf(tilt) + by))]!

/** How far the ground axes rise per unit, by view: parallel projection, so there is no foreshortening with distance. */
const RISE: Readonly<Record<Tilt, { x: number; y: number }>> = { left: { x: 0.34, y: 0.66 }, centre: { x: 0.5, y: 0.5 }, right: { x: 0.66, y: 0.34 } }

export interface P2 { x: number; y: number }

/** Ground position (gx, gy) and height z to the screen. Height goes straight up and is never scaled by position or tilt. */
export function project(gx: number, gy: number, z: number, tilt: Tilt = 'centre'): P2 {
  const r = RISE[tilt]
  return { x: round(gx - gy), y: round(gx * r.x + gy * r.y - z) }
}

export interface Block {
  left: string
  right: string
  top: string
  /** The top face's centre, for a label. */
  cap: P2
  /** The screen height of the front edge: equal values give equal heights. */
  height: number
}

const points = (ps: readonly P2[]) => ps.map((p) => `${p.x},${p.y}`).join(' ')

/** The three visible faces of a block standing at (gx, gy). */
export function block(gx: number, gy: number, width: number, depth: number, height: number, tilt: Tilt = 'centre'): Block {
  const at = (dx: number, dy: number, z: number) => project(gx + dx, gy + dy, z, tilt)
  const front = at(width, depth, 0)
  const frontTop = at(width, depth, height)
  return {
    left: points([at(0, depth, 0), front, frontTop, at(0, depth, height)]),
    right: points([front, at(width, 0, 0), at(width, 0, height), frontTop]),
    top: points([at(0, 0, height), at(width, 0, height), frontTop, at(0, depth, height)]),
    cap: at(width / 2, depth / 2, height),
    height: round(front.y - frontTop.y),
  }
}

/** Painter's order: furthest first. */
export const drawOrder = <T extends { gx: number; gy: number }>(items: readonly T[]): T[] => [...items].sort((a, b) => a.gx + a.gy - (b.gx + b.gy) || a.gx - b.gx)

/** A view box holding every block, with room for labels under the baseline. */
export function viewBox(blocks: readonly Block[], pad = 8, below = 16): string {
  const all = blocks.flatMap((b) => [b.left, b.right, b.top]).join(' ').split(' ').filter(Boolean).map((s) => s.split(',').map(Number))
  if (all.length === 0) return '0 0 1 1'
  const xs = all.map((p) => p[0]!)
  const ys = all.map((p) => p[1]!)
  const x = Math.min(...xs) - pad
  const y = Math.min(...ys) - pad
  return `${round(x)} ${round(y)} ${round(Math.max(...xs) + pad - x)} ${round(Math.max(...ys) + below + pad - y)}`
}

/** Heights from zero: the tallest value is `tallest`; a missing or negative value has no height. */
export function heights(values: readonly (number | null | undefined)[], tallest: number): number[] {
  const max = Math.max(0, ...values.filter((v): v is number => typeof v === 'number' && Number.isFinite(v)))
  return values.map((v) => (typeof v === 'number' && v > 0 && max > 0 ? round((v / max) * tallest) : 0))
}

/** The most blocks one view draws before the rest are grouped into a list (a starting value, untuned). */
export const MAX_BLOCKS = 120
