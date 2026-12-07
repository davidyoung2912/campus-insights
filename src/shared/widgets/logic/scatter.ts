/** Scatter geometry: x and y are both numbers from the server. A point missing either has no dot. Pure. */
import type { ChartSeriesInput } from './chart'
import { isNumber } from './format'

export interface Dot { label: string; xv: number; yv: number; cx: number; cy: number; route?: string }
export interface Scatter { dots: Dot[]; xmin: number; xmax: number; ymin: number; ymax: number }

const pad = (lo: number, hi: number): [number, number] => {
  const span = hi - lo || Math.abs(hi) * 0.1 || 1
  return [lo - span * 0.1, hi + span * 0.1]
}

export function scatter(series: ChartSeriesInput | undefined, width: number, height: number, margin = { left: 44, right: 14, top: 12, bottom: 34 }): Scatter | null {
  if (!series) return null
  const pts = series.points.flatMap((p) => {
    const x = typeof p.x === 'number' ? p.x : Number(p.x)
    return isNumber(p.y) && Number.isFinite(x) ? [{ x, y: p.y, label: p.label ?? String(p.x), route: p.route }] : []
  })
  if (pts.length < 2) return null
  const [xmin, xmax] = pad(Math.min(...pts.map((p) => p.x)), Math.max(...pts.map((p) => p.x)))
  const [ymin, ymax] = pad(Math.min(...pts.map((p) => p.y)), Math.max(...pts.map((p) => p.y)))
  const w = width - margin.left - margin.right, h = height - margin.top - margin.bottom
  return {
    xmin, xmax, ymin, ymax,
    dots: pts.map((p) => ({ label: p.label, xv: p.x, yv: p.y, route: p.route, cx: Math.round((margin.left + w * ((p.x - xmin) / (xmax - xmin))) * 10) / 10, cy: Math.round((margin.top + h * (1 - (p.y - ymin) / (ymax - ymin))) * 10) / 10 })),
  }
}
