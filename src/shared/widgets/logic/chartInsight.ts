/**
 * Plain-language observations about the values a chart is showing, each with the points it is about so the chart can highlight them ("Show me"). Pure.
 * It restates and compares the drawn values (direction, peak and low, biggest move, outliers, shares, drops, target position, gaps); it never produces a new measure.
 */
import { categories, valueAt, type ChartKind, type ChartSeriesInput } from './chart'
import { comparisonBasis } from './chartBasis'
import { isAdditive, isTimeAxis } from './chartViews'
import { formatValue, isNumber } from './format'

/** What an observation points at. An undefined `label` means every category; an undefined `seriesId` means every series. */
export interface Mark { label?: string; seriesId?: string }
export interface Insight { text: string; marks: Mark[] }

/** A move smaller than this share of the series' range counts as steady, as does one under STEADY_LEVEL of the latest value. */
export const STEADY_SHARE = 0.05
export const STEADY_LEVEL = 0.01
/** Most observations a chart offers. */
export const MAX_INSIGHTS = 5
/** A value this many standard deviations from the mean is called out as standing apart (needs at least OUTLIER_MIN values). */
export const OUTLIER_SIGMA = 2
export const OUTLIER_MIN = 6
/** An item under this share of an additive total is "small". */
export const SMALL_SHARE = 0.05

/** True when a drawn element with this category label and series is one of the marks. */
export const isMarked = (marks: readonly Mark[], label: string, seriesId?: string): boolean =>
  marks.some((m) => (m.label === undefined || m.label === label) && (m.seriesId === undefined || seriesId === undefined || m.seriesId === seriesId))

interface Pt { label: string; value: number; target: number | null }

function pointsOf(s: ChartSeriesInput, cats: readonly (string | number)[]): { pts: Pt[]; missing: number } {
  const pts: Pt[] = []
  let missing = 0
  for (const c of cats) {
    const v = valueAt(s, c)
    if (v === null) { missing++; continue }
    const p = s.points.find((q) => q.x === c)
    pts.push({ label: p?.label ?? String(c), value: v, target: isNumber(p?.target) ? p.target : null })
  }
  return { pts, missing }
}

const mean = (xs: readonly number[]) => xs.reduce((a, b) => a + b, 0) / xs.length
const sd = (xs: readonly number[]) => { const m = mean(xs); return Math.sqrt(mean(xs.map((x) => (x - m) ** 2))) }
const plural = (n: number, one: string, many: string) => `${n} ${n === 1 ? one : many}`
const times = (a: number, b: number) => (b > 0 ? `${(Math.round((a / b) * 10) / 10).toString()} times` : null)

/** How big a change is in words people use: percentage points for a percentage, otherwise a percent of where it started. */
export function moveText(from: number, to: number, unit: string): string {
  const d = Math.abs(to - from)
  if (unit === 'PERCENT') return `${(Math.round(d * 1000) / 10).toFixed(1)} points`
  if (from !== 0) return `${(Math.round((d / Math.abs(from)) * 1000) / 10).toFixed(1)}%`
  return formatValue(d, unit)
}

function timeInsights(live: ChartSeriesInput[], additive: boolean): Insight[] {
  const first = live[0]
  const cats = categories(live)
  const { pts, missing } = pointsOf(first, cats)
  const out: Insight[] = []
  if (pts.length < 3) return out
  const unit = first.unit ?? 'COUNT'
  const fmt = (v: number) => formatValue(v, unit)
  const n = first.name
  const only = (...l: string[]): Mark[] => l.map((label) => ({ label, seriesId: first.id }))
  const a = pts[0]
  const z = pts[pts.length - 1]
  const hi = pts.reduce((p, q) => (q.value > p.value ? q : p))
  const lo = pts.reduce((p, q) => (q.value < p.value ? q : p))
  const range = hi.value - lo.value
  const move = z.value - a.value
  const steady = range === 0 || Math.abs(move) < range * STEADY_SHARE || Math.abs(move) < Math.abs(z.value) * STEADY_LEVEL
  out.push(steady
    ? { text: `${n} has held steady near ${fmt(z.value)} from ${a.label} to ${z.label}.`, marks: only(a.label, z.label) }
    : { text: `${n} ${move > 0 ? 'rose' : 'fell'} ${moveText(a.value, z.value, unit)}, from ${fmt(a.value)} in ${a.label} to ${fmt(z.value)} in ${z.label}.`, marks: only(a.label, z.label) })

  const monthly = cats.every((c) => typeof c === 'string' && /^\d{4}-\d{2}$/.test(c))
  if (monthly && cats.length >= 13) {
    const yearAgo = valueAt(first, cats[cats.length - 13])
    const label = first.points.find((q) => q.x === cats[cats.length - 13])?.label ?? String(cats[cats.length - 13])
    if (yearAgo !== null && yearAgo !== z.value) out.push({ text: `Against the same month a year earlier (${label}, ${fmt(yearAgo)}), it is ${z.value > yearAgo ? 'up' : 'down'} ${moveText(yearAgo, z.value, unit)}. That comparison ignores seasonal swings.`, marks: only(label, z.label) })
  }

  const steps = pts.slice(1).map((p, i) => p.value - pts[i].value)
  let run = 0
  const dir = Math.sign(steps[steps.length - 1])
  for (let i = steps.length - 1; i >= 0 && dir !== 0 && Math.sign(steps[i]) === dir; i--) run++
  if (run >= 3) out.push({ text: `${n} has ${dir > 0 ? 'risen' : 'fallen'} ${run} periods in a row, so the move is a run, not a blip.`, marks: only(...pts.slice(-run - 1).map((p) => p.label)) })

  if (pts.length >= 4) {
    const abs = steps.map(Math.abs)
    const big = abs.indexOf(Math.max(...abs))
    const typical = [...abs].sort((x, y) => x - y)[Math.floor(abs.length / 2)]
    if (abs[big] > 0 && abs[big] >= typical * 2) out.push({ text: `The biggest single move was ${steps[big] > 0 ? 'up' : 'down'} ${moveText(pts[big].value, pts[big + 1].value, unit)}, between ${pts[big].label} and ${pts[big + 1].label}. Worth asking what changed then.`, marks: only(pts[big].label, pts[big + 1].label) })
  }

  if (range > 0) {
    const parts: Insight[] = []
    if (hi !== z && hi !== a) parts.push({ text: `peak of ${fmt(hi.value)} in ${hi.label}`, marks: only(hi.label) })
    if (lo !== z && lo !== a) parts.push({ text: `low of ${fmt(lo.value)} in ${lo.label}`, marks: only(lo.label) })
    if (parts.length) out.push({ text: `It touched a ${parts.map((p) => p.text).join(' and a ')}.`, marks: parts.flatMap((p) => p.marks) })
  }

  if (pts.length >= OUTLIER_MIN) {
    const s = sd(pts.map((p) => p.value))
    const m = mean(pts.map((p) => p.value))
    const odd = s > 0 ? pts.filter((p) => Math.abs(p.value - m) > OUTLIER_SIGMA * s) : []
    if (odd.length) out.push({ text: `${odd.map((p) => p.label).join(' and ')} ${odd.length === 1 ? 'stands' : 'stand'} well apart from the rest of the series.`, marks: only(...odd.map((p) => p.label)) })
  }

  const withTarget = pts.filter((p) => p.target !== null)
  if (withTarget.length) {
    const met = withTarget.filter((p) => p.value >= (p.target as number))
    const t = z.target
    const where = t === null ? '' : z.value >= t ? `The latest value is above its target of ${fmt(t)}. ` : `The latest value is below its target of ${fmt(t)}. `
    out.push({ text: `${where}The target was met in ${met.length} of ${withTarget.length} periods.`, marks: met.length === withTarget.length ? only(z.label) : only(...withTarget.filter((p) => p.value < (p.target as number)).map((p) => p.label)) })
  } else if (pts.length >= 4) {
    const avg = mean(pts.map((p) => p.value))
    if (Math.abs(z.value - avg) >= Math.abs(avg) * STEADY_LEVEL * 2) out.push({ text: `The latest ${fmt(z.value)} is ${z.value > avg ? 'above' : 'below'} the ${pts.length}-period average of ${fmt(avg)}.`, marks: only(z.label) })
  }

  const basis = !additive && live.length === 2 ? comparisonBasis(live) : null
  if (basis) out.unshift({ text: basis.text, marks: [{ label: basis.at }, ...(basis.since ? [{ label: basis.since }] : [])] })
  if (live.length > 1 && !basis) {
    const lasts = live.map((s) => ({ s, p: pointsOf(s, cats).pts.at(-1) })).filter((x): x is { s: ChartSeriesInput; p: Pt } => !!x.p).sort((x, y) => y.p.value - x.p.value)
    if (lasts.length > 1) {
      const top = lasts[0], bottom = lasts[lasts.length - 1]
      const share = additive ? lasts.reduce((acc, x) => acc + x.p.value, 0) : 0
      out.push(top.p.value === bottom.p.value ? { text: `At ${top.p.label}, every series is level at ${formatValue(top.p.value, top.s.unit ?? 'COUNT')}.`, marks: [{ label: top.p.label }] } : {
        text: additive && share > 0
          ? `${top.s.name} is the largest part at ${top.p.label}, ${formatValue(top.p.value / share, 'PERCENT')} of the total.`
          : `At ${top.p.label}, ${top.s.name} is highest at ${formatValue(top.p.value, top.s.unit ?? 'COUNT')} and ${bottom.s.name} lowest at ${formatValue(bottom.p.value, bottom.s.unit ?? 'COUNT')}.`,
        marks: additive ? [{ seriesId: top.s.id, label: top.p.label }] : [{ seriesId: top.s.id, label: top.p.label }, { seriesId: bottom.s.id, label: bottom.p.label }],
      })
    }
  }
  if (live.length > 1) {
    const [x, y] = live
    const xs = cats.map((c) => valueAt(x, c)), ys = cats.map((c) => valueAt(y, c))
    const idx = cats.map((_, i) => i).filter((i) => xs[i] !== null && ys[i] !== null)
    const diff = idx.map((i) => (xs[i] as number) - (ys[i] as number))
    const lab = (i: number) => x.points.find((q) => q.x === cats[i])?.label ?? String(cats[i])
    let cross = -1
    for (let k = 1; k < diff.length; k++) if (Math.sign(diff[k]) !== 0 && Math.sign(diff[k - 1]) !== 0 && Math.sign(diff[k]) !== Math.sign(diff[k - 1])) cross = k
    if (cross > 0) out.push({ text: `${diff[cross] > 0 ? x.name : y.name} overtook ${diff[cross] > 0 ? y.name : x.name} at ${lab(idx[cross])} and has stayed ahead since.`.replace(' and has stayed ahead since', cross === diff.length - 1 ? '' : ' and has stayed ahead since'), marks: [{ label: lab(idx[cross - 1]) }, { label: lab(idx[cross]) }] })
    else if (diff.length >= 4 && (x.unit ?? 'COUNT') === (y.unit ?? 'COUNT')) {
      const g0 = Math.abs(diff[0]), g1 = Math.abs(diff[diff.length - 1])
      if (Math.abs(g1 - g0) >= Math.max(g0, g1) * 0.25) out.push({ text: `The gap between ${x.name} and ${y.name} has ${g1 > g0 ? 'widened' : 'narrowed'}, from ${formatValue(g0, x.unit ?? 'COUNT')} to ${formatValue(g1, x.unit ?? 'COUNT')}.`, marks: [{ label: lab(idx[0]) }, { label: lab(idx[idx.length - 1]) }] })
    }
  }
  if (missing > 0) out.push({ text: `${plural(missing, 'period has', 'periods have')} no value, shown as a gap, never as zero.`, marks: [] })
  return out
}

function rankInsights(s: ChartSeriesInput, kind: ChartKind): Insight[] {
  const unit = s.unit ?? 'COUNT'
  const fmt = (v: number) => formatValue(v, unit)
  const pts = s.points.flatMap((p) => (isNumber(p.y) ? [{ label: p.label ?? String(p.x), value: p.y }] : []))
  const missing = s.points.length - pts.length
  const out: Insight[] = []
  if (pts.length < 3) return out
  const sorted = [...pts].sort((a, b) => b.value - a.value)
  const top = sorted[0], bottom = sorted[sorted.length - 1]
  const total = pts.reduce((a, p) => a + p.value, 0)
  const add = isAdditive(unit) && pts.every((p) => p.value >= 0) && total > 0
  const ratio = bottom.value > 0 ? times(top.value, bottom.value) : null
  if (top.value !== bottom.value) out.push({ text: `${top.label} leads at ${fmt(top.value)}${add ? `, ${formatValue(top.value / total, 'PERCENT')} of the total` : ''}; ${bottom.label} is lowest at ${fmt(bottom.value)}${ratio ? `, ${ratio} smaller` : ''}.`, marks: [{ label: top.label }, { label: bottom.label }] })
  const avg = mean(pts.map((p) => p.value))
  const above = pts.filter((p) => p.value > avg)
  if (above.length > 0 && above.length < pts.length) out.push({ text: `${above.length} of ${pts.length} are above the average of ${fmt(avg)}${above.length <= pts.length / 2 ? ', so a few items carry the rest' : ''}.`, marks: above.map((p) => ({ label: p.label })) })
  if (add && pts.length >= 4) {
    const k = pts.length >= 6 ? 3 : 2
    const share = sorted.slice(0, k).reduce((a, p) => a + p.value, 0) / total
    if (share >= 0.5) out.push({ text: `The top ${k} make up ${formatValue(share, 'PERCENT')} of the total, so it is concentrated.`, marks: sorted.slice(0, k).map((p) => ({ label: p.label })) })
    const small = pts.filter((p) => p.value / total < SMALL_SHARE)
    if (small.length && small.length < pts.length && kind !== 'DONUT' && kind !== 'TREEMAP') out.push({ text: `${small.map((p) => p.label).join(', ')} ${small.length === 1 ? 'is' : 'are each'} under ${formatValue(SMALL_SHARE, 'PERCENT')} of the total.`, marks: small.map((p) => ({ label: p.label })) })
    else if (small.length && small.length < pts.length) out.push({ text: `${small.map((p) => p.label).join(', ')} ${small.length === 1 ? 'is' : 'are each'} too small to read easily, under ${formatValue(SMALL_SHARE, 'PERCENT')} of the whole.`, marks: small.map((p) => ({ label: p.label })) })
  }
  if (pts.length >= OUTLIER_MIN) {
    const sigma = sd(pts.map((p) => p.value))
    const odd = sigma > 0 ? pts.filter((p) => Math.abs(p.value - avg) > OUTLIER_SIGMA * sigma) : []
    if (odd.length) out.push({ text: `${odd.map((p) => p.label).join(' and ')} ${odd.length === 1 ? 'stands' : 'stand'} far from the others.`, marks: odd.map((p) => ({ label: p.label })) })
  }
  if (missing > 0) out.push({ text: `${plural(missing, 'item has', 'items have')} no value and ${missing === 1 ? 'is' : 'are'} left out.`, marks: [] })
  return out
}

function funnelInsights(s: ChartSeriesInput): Insight[] {
  const unit = s.unit ?? 'COUNT'
  const steps = s.points.flatMap((p) => (isNumber(p.y) ? [{ label: p.label ?? String(p.x), value: p.y }] : []))
  const out: Insight[] = []
  if (steps.length < 2 || steps[0].value <= 0) return out
  const a = steps[0], z = steps[steps.length - 1]
  out.push({ text: `${formatValue(z.value / a.value, 'PERCENT')} make it from ${a.label} (${formatValue(a.value, unit)}) to ${z.label} (${formatValue(z.value, unit)}).`, marks: [{ label: a.label }, { label: z.label }] })
  const conv = steps.slice(1).map((p, i) => ({ from: steps[i], to: p, r: steps[i].value > 0 ? p.value / steps[i].value : null })).filter((c): c is { from: typeof a; to: typeof a; r: number } => c.r !== null)
  if (conv.length >= 2) {
    const worst = conv.reduce((p, q) => (q.r < p.r ? q : p))
    const best = conv.reduce((p, q) => (q.r > p.r ? q : p))
    out.push({ text: `The biggest drop is ${worst.from.label} to ${worst.to.label}: only ${formatValue(worst.r, 'PERCENT')} continue. That is the step to work on.`, marks: [{ label: worst.from.label }, { label: worst.to.label }] })
    if (best !== worst) out.push({ text: `The strongest step is ${best.from.label} to ${best.to.label}, keeping ${formatValue(best.r, 'PERCENT')}.`, marks: [{ label: best.from.label }, { label: best.to.label }] })
  } else if (conv.length === 1) out.push({ text: `${formatValue(conv[0].r, 'PERCENT')} continue from ${conv[0].from.label} to ${conv[0].to.label}.`, marks: [{ label: conv[0].from.label }, { label: conv[0].to.label }] })
  return out
}

function scatterInsights(s: ChartSeriesInput): Insight[] {
  const unit = s.unit ?? 'COUNT'
  const xUnit = s.xUnit ?? unit
  const pts = s.points.flatMap((p) => { const x = typeof p.x === 'number' ? p.x : Number(p.x); return isNumber(p.y) && Number.isFinite(x) ? [{ label: p.label ?? String(p.x), x, y: p.y }] : [] })
  const out: Insight[] = []
  if (pts.length < 3) return out
  const topY = pts.reduce((p, q) => (q.y > p.y ? q : p)), lowY = pts.reduce((p, q) => (q.y < p.y ? q : p))
  const topX = pts.reduce((p, q) => (q.x > p.x ? q : p))
  if (topY !== lowY) out.push({ text: `${topY.label} is highest up at ${formatValue(topY.y, unit)}; ${lowY.label} is lowest at ${formatValue(lowY.y, unit)}.`, marks: [{ label: topY.label }, { label: lowY.label }] })
  if (topX !== topY) out.push({ text: `${topX.label} is furthest across at ${formatValue(topX.x, xUnit)}.`, marks: [{ label: topX.label }] })
  if (pts.length >= 5) {
    const mx = mean(pts.map((p) => p.x)), my = mean(pts.map((p) => p.y))
    const sx = sd(pts.map((p) => p.x)), sy = sd(pts.map((p) => p.y))
    if (sx > 0 && sy > 0) {
      const r = mean(pts.map((p) => ((p.x - mx) / sx) * ((p.y - my) / sy)))
      if (Math.abs(r) >= 0.6) out.push({ text: `The points slope ${r > 0 ? 'upward' : 'downward'}: further across tends to mean ${r > 0 ? 'higher' : 'lower'} up, a ${Math.abs(r) >= 0.85 ? 'strong' : 'fairly strong'} pattern.`, marks: [] })
      else out.push({ text: 'The points show no clear pattern between across and up.', marks: [] })
      const far = pts.filter((p) => Math.abs((p.y - my) / sy) > OUTLIER_SIGMA)
      if (far.length) out.push({ text: `${far.map((p) => p.label).join(' and ')} ${far.length === 1 ? 'sits' : 'sit'} far from the rest.`, marks: far.map((p) => ({ label: p.label })) })
    }
  }
  return out
}

function heatInsights(live: ChartSeriesInput[]): Insight[] {
  const cats = categories(live)
  const cells = live.flatMap((s) => cats.flatMap((c) => { const v = valueAt(s, c); const p = s.points.find((q) => q.x === c); return v === null ? [] : [{ s, label: p?.label ?? String(c), v }] }))
  const out: Insight[] = []
  if (cells.length < 3) return out
  const sameUnit = live.every((s) => (s.unit ?? 'COUNT') === (live[0].unit ?? 'COUNT'))
  const pool = sameUnit ? cells : cells.filter((c) => c.s === live[0])
  if (pool.length >= 2) {
    const hot = pool.reduce((p, q) => (q.v > p.v ? q : p)), cold = pool.reduce((p, q) => (q.v < p.v ? q : p))
    if (hot !== cold) out.push({ text: `The hottest cell is ${hot.s.name} in ${hot.label} at ${formatValue(hot.v, hot.s.unit ?? 'COUNT')}; the coldest is ${cold.s.name} in ${cold.label} at ${formatValue(cold.v, cold.s.unit ?? 'COUNT')}.`, marks: [{ seriesId: hot.s.id, label: hot.label }, { seriesId: cold.s.id, label: cold.label }] })
  }
  if (live.length >= 3) {
    const peaks = live.map((s) => { const row = cells.filter((c) => c.s === s); return row.length ? row.reduce((p, q) => (q.v > p.v ? q : p)) : null }).filter((x): x is NonNullable<typeof x> => x !== null)
    const counts = new Map<string, number>()
    for (const p of peaks) counts.set(p.label, (counts.get(p.label) ?? 0) + 1)
    const [label, n] = [...counts.entries()].sort((a, b) => b[1] - a[1])[0]
    if (n >= 2 && n >= peaks.length / 2) out.push({ text: `${n} of ${peaks.length} rows peak in ${label}, a shared high point.`, marks: peaks.filter((p) => p.label === label).map((p) => ({ seriesId: p.s.id, label })) })
  }
  const empty = live.length * cats.length - cells.length
  if (empty > 0) out.push({ text: `${plural(empty, 'cell has', 'cells have')} no value.`, marks: [] })
  return out
}

function flowInsights(live: ChartSeriesInput[]): Insight[] {
  const cats = categories(live)
  const links = cats.flatMap((c) => live.flatMap((s) => { const v = valueAt(s, c); return isNumber(v) && v > 0 ? [{ s, c: String(s.points.find((q) => q.x === c)?.label ?? c), v }] : [] }))
  const out: Insight[] = []
  const total = links.reduce((a, l) => a + l.v, 0)
  if (links.length < 2 || total <= 0) return out
  const unit = live[0].unit ?? 'COUNT'
  const big = links.reduce((p, q) => (q.v > p.v ? q : p))
  out.push({ text: `The largest flow is ${big.c} to ${big.s.name}: ${formatValue(big.v, unit)}, ${formatValue(big.v / total, 'PERCENT')} of everything.`, marks: [{ label: big.c, seriesId: big.s.id }] })
  const bySource = new Map<string, number>()
  const byOutcome = new Map<string, { n: string; v: number }>()
  for (const l of links) { bySource.set(l.c, (bySource.get(l.c) ?? 0) + l.v); byOutcome.set(l.s.id, { n: l.s.name, v: (byOutcome.get(l.s.id)?.v ?? 0) + l.v }) }
  const src = [...bySource.entries()].sort((a, b) => b[1] - a[1])[0]
  const outc = [...byOutcome.entries()].sort((a, b) => b[1].v - a[1].v)[0]
  if (bySource.size > 1) out.push({ text: `${src[0]} supplies the most, ${formatValue(src[1] / total, 'PERCENT')} of the total.`, marks: [{ label: src[0] }] })
  if (byOutcome.size > 1) out.push({ text: `${outc[1].n} receives the most, ${formatValue(outc[1].v / total, 'PERCENT')} of the total.`, marks: [{ seriesId: outc[0] }] })
  return out
}

/** Up to MAX_INSIGHTS observations for the chart as drawn (the visible series, the zoomed range, the chosen kind), most useful first. Empty when there is too little to say. */
export function chartInsights(kind: ChartKind, series: readonly ChartSeriesInput[]): Insight[] {
  const live = series.filter((s) => s.points.some((p) => isNumber(p.y)))
  const first = live[0]
  if (!first) return []
  let out: Insight[]
  switch (kind) {
    case 'FUNNEL': out = funnelInsights(first); break
    case 'HBAR': case 'DONUT': case 'TREEMAP': out = rankInsights(first, kind); break
    case 'SCATTER': out = scatterInsights(first); break
    case 'HEATMAP': out = heatInsights(live); break
    case 'SANKEY': out = flowInsights(live); break
    default: out = isTimeAxis(live) ? timeInsights(live, kind === 'STACKED_BAR' || kind === 'STACKED_AREA') : rankInsights(first, kind)
  }
  return out.slice(0, MAX_INSIGHTS)
}
