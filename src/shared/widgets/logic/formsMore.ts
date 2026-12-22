/**
 * The second set of chart forms (industry expansion V0): the geometry, and the table and sentence that say the same thing without the picture. Pure.
 * Every figure comes from the server; only positions on the screen are worked out here. A mark is identified by its series id and the point's `x`.
 */
import { categories, type ChartKind, type ChartPointInput, type ChartSeriesInput } from './chart'
import { isNumber, NOT_AVAILABLE } from './format'
import { extent, place, pointName, stateOf, valueText, type FormTable } from './formsShared'

export type MoreFormKind =
  | 'SURVIVAL' | 'BOXPLOT' | 'HISTOGRAM' | 'DUMBBELL' | 'DIVERGING' | 'BUMP' | 'TORNADO' | 'MARIMEKKO' | 'BUBBLE' | 'PUNCHCARD'
  | 'UPTIME' | 'STRIP' | 'WAFFLE' | 'HORIZON' | 'SITEPLAN' | 'ROOMBOARD' | 'CRITICALPATH' | 'PROCESSMAP' | 'METRICTREE' | 'SCHEDULEBOARD'

export const MORE_NOUN: Record<MoreFormKind, string> = {
  SURVIVAL: 'survival curve', BOXPLOT: 'box plot', HISTOGRAM: 'histogram', DUMBBELL: 'dumbbell chart', DIVERGING: 'chart either side of zero', BUMP: 'rank chart',
  TORNADO: 'tornado chart', MARIMEKKO: 'size and mix chart', BUBBLE: 'bubble chart', PUNCHCARD: 'punch card', UPTIME: 'uptime strip', STRIP: 'strip chart',
  WAFFLE: 'waffle chart', HORIZON: 'horizon chart', SITEPLAN: 'site plan', ROOMBOARD: 'room board', CRITICALPATH: 'dependency chart', PROCESSMAP: 'process map',
  METRICTREE: 'metric tree', SCHEDULEBOARD: 'schedule board',
}
export const MORE_KINDS = Object.keys(MORE_NOUN) as readonly MoreFormKind[]
export const isMore = (kind: ChartKind): kind is MoreFormKind => kind in MORE_NOUN

/** When each form may be offered (industry plan section 5). Starting values, untuned. */
export const BOXPLOT_MIN_OBSERVATIONS = 5
export const BUMP_MAX_LINES = 16
export const HORIZON_MIN_SERIES = 8
export const HORIZON_BANDS = 3
export const WAFFLE_MAX_PARTS = 4

const round = (n: number): number => Math.round(n * 10000) / 10000
const unitOf = (series: readonly ChartSeriesInput[]): string => series[0]?.unit ?? 'COUNT'
const present = (series: ChartSeriesInput | undefined) => (series?.points ?? []).filter((p): p is ChartPointInput & { y: number } => isNumber(p.y))

/** A cohort's share still in place. The curve steps down and never rises; a cohort that does rise is not one fixed starting group, so it is left out. */
export function survivalCurves(series: readonly ChartSeriesInput[]) {
  return series.flatMap((s) => {
    const points = present(s)
    const rises = points.some((p, i) => i > 0 && p.y > points[i - 1]!.y)
    return points.length && !rises ? [{ id: s.id, name: s.name, points: points.map((p) => ({ label: pointName(p), value: p.y })) }] : []
  })
}

export interface BoxRow { label: string; n: number | null; low: number; q1: number; median: number; q3: number; high: number; outliers: number[]; at: { low: number; q1: number; median: number; q3: number; high: number; outliers: number[] } }
/** One box for each group with enough observations (`size` is their count); the server sends the quartiles. */
export function boxRows(series: ChartSeriesInput | undefined): BoxRow[] {
  const points = present(series).filter((p) => (p.size ?? 0) >= BOXPLOT_MIN_OBSERVATIONS && [p.low, p.q1, p.q3, p.high].every(isNumber))
  const [lo, hi] = extent(points.flatMap((p) => [p.low, p.high, ...(p.outliers ?? [])]))
  const at = (v: number) => round(place(v, lo, hi))
  return points.map((p) => {
    const box = { low: p.low!, q1: p.q1!, median: p.y, q3: p.q3!, high: p.high!, outliers: [...(p.outliers ?? [])] }
    return { label: pointName(p), n: p.size ?? null, ...box, at: { low: at(box.low), q1: at(box.q1), median: at(box.median), q3: at(box.q3), high: at(box.high), outliers: box.outliers.map(at) } }
  })
}

/** Bars side by side; the server has already put the values into equal bins, in order. */
export function histogramBars(series: ChartSeriesInput | undefined) {
  const points = present(series)
  const top = Math.max(0, ...points.map((p) => p.y))
  return points.map((p) => ({ label: pointName(p), value: p.y, height: top > 0 ? round(p.y / top) : 0 }))
}

/** Two values a row on one scale: the two series must share a unit. */
export function dumbbellRows(series: readonly ChartSeriesInput[]) {
  const [a, b] = series
  if (!a || !b || (a.unit ?? 'COUNT') !== (b.unit ?? 'COUNT')) return []
  const rows = categories([a, b]).flatMap((x) => {
    const p = a.points.find((q) => q.x === x), q = b.points.find((r) => r.x === x)
    return isNumber(p?.y) && isNumber(q?.y) ? [{ label: pointName(p!), first: p!.y as number, second: q!.y as number }] : []
  })
  const [lo, hi] = extent(rows.flatMap((r) => [r.first, r.second]))
  return rows.map((r) => ({ ...r, firstAt: round(place(r.first, lo, hi)), secondAt: round(place(r.second, lo, hi)) }))
}

/** Either side of zero. Two series are two named directions (the first goes left, both as magnitudes); one series goes by its sign. */
export function divergingRows(series: readonly ChartSeriesInput[]) {
  const [a, b] = series
  if (!a) return []
  const rows = categories(b ? [a, b] : [a]).map((x) => {
    const p = a.points.find((q) => q.x === x), q = b?.points.find((r) => r.x === x)
    const signed = isNumber(p?.y) ? (p!.y as number) : null
    const left = b ? (signed === null ? null : Math.abs(signed)) : signed !== null && signed < 0 ? -signed : null
    const right = b ? (isNumber(q?.y) ? Math.abs(q!.y as number) : null) : signed !== null && signed >= 0 ? signed : null
    return { label: pointName((p ?? q)!), left, right }
  })
  const top = Math.max(0, ...rows.flatMap((r) => [r.left ?? 0, r.right ?? 0]))
  return rows.map((r) => ({ ...r, leftWidth: top > 0 && r.left !== null ? round(r.left / top) : 0, rightWidth: top > 0 && r.right !== null ? round(r.right / top) : 0 }))
}

/** Rank over time, 1 at the top; `y` is the rank the server worked out. */
export function bumpLines(series: readonly ChartSeriesInput[]) {
  const cols = categories(series)
  const [lo, hi] = extent(series.flatMap((s) => s.points.map((p) => p.y)))
  return {
    cols: cols.map(String),
    lines: series.slice(0, BUMP_MAX_LINES).map((s) => ({
      id: s.id,
      name: s.name,
      points: cols.map((c, i) => {
        const p = s.points.find((q) => q.x === c)
        return isNumber(p?.y) ? { rank: p!.y as number, x: round(place(i, 0, Math.max(1, cols.length - 1))), y: round(place(p!.y as number, lo, hi)) } : null
      }),
    })),
  }
}

/** One assumption a row: the result under its low and high case, against the base (the point's `target`). The widest swing comes first. */
export function tornadoRows(series: readonly ChartSeriesInput[]) {
  const [low, high] = series
  if (!low || !high) return []
  const rows = categories([low, high]).flatMap((x) => {
    const p = low.points.find((q) => q.x === x), q = high.points.find((r) => r.x === x)
    const base = isNumber(p?.target) ? p!.target! : isNumber(q?.target) ? q!.target! : null
    return isNumber(p?.y) && isNumber(q?.y) && base !== null ? [{ label: pointName(p!), low: p!.y as number, high: q!.y as number, base }] : []
  }).toSorted((a, b) => Math.abs(b.high - b.low) - Math.abs(a.high - a.low))
  const [lo, hi] = extent(rows.flatMap((r) => [r.low, r.high, r.base]))
  const at = (v: number) => round(place(v, lo, hi))
  return rows.map((r) => ({ ...r, lowAt: at(r.low), highAt: at(r.high), baseAt: at(r.base) }))
}

/** Column width is the column's total and each part's height its share of it. Additive, non-negative values only. */
export function marimekkoColumns(series: readonly ChartSeriesInput[]) {
  const cols = categories(series).map((x) => {
    const parts = series.flatMap((s, i) => {
      const p = s.points.find((q) => q.x === x)
      return isNumber(p?.y) && (p!.y as number) > 0 ? [{ series: i, name: s.name, value: p!.y as number, label: pointName(p!) }] : []
    })
    return { x, label: parts[0]?.label ?? String(x), total: parts.reduce((a, p) => a + p.value, 0), parts }
  }).filter((c) => c.total > 0)
  const all = cols.reduce((a, c) => a + c.total, 0)
  let across = 0
  return cols.map((c) => {
    let up = 0
    const column = {
      label: c.label,
      total: c.total,
      left: round(across / all),
      width: round(c.total / all),
      parts: c.parts.map((p) => { const part = { ...p, top: round(up / c.total), height: round(p.value / c.total) }; up += p.value; return part }),
    }
    across += c.total
    return column
  })
}

/** Across is the point's `x`, up its `y`, and the area (not the radius) is proportional to `size`. */
export function bubbles(series: ChartSeriesInput | undefined) {
  const points = present(series).filter((p) => isNumber(Number(p.x)) && isNumber(p.size) && p.size! >= 0)
  const [x0, x1] = extent(points.map((p) => Number(p.x)))
  const [y0, y1] = extent(points.map((p) => p.y))
  const top = Math.max(0, ...points.map((p) => p.size!))
  return points.map((p) => ({ label: pointName(p), across: Number(p.x), up: p.y, size: p.size!, cx: round(place(Number(p.x), x0, x1)), cy: round(place(p.y, y0, y1)), r: top > 0 ? round(Math.sqrt(p.size! / top)) : 0 }))
}

/** A row a weekday, a column an hour; the dot's area is the count. */
export function punchcard(series: readonly ChartSeriesInput[]) {
  const cols = categories(series)
  const top = Math.max(0, ...series.flatMap((s) => s.points.map((p) => (isNumber(p.y) ? p.y : 0))))
  return {
    cols: cols.map(String),
    rows: series.map((s) => ({
      id: s.id,
      name: s.name,
      cells: cols.map((c) => {
        const p = s.points.find((q) => q.x === c)
        const value = isNumber(p?.y) ? (p!.y as number) : null
        return { value, r: value !== null && value > 0 && top > 0 ? round(Math.sqrt(value / top)) : 0 }
      }),
    })),
  }
}

/** One cell a day by state, the same states as a status grid. */
export function uptimeRows(series: readonly ChartSeriesInput[]) {
  return series.map((s) => ({ id: s.id, name: s.name, days: s.points.map((p) => ({ date: String(p.x), state: stateOf(p.y) })) }))
}

/** Every item on one line. A point whose `group` is SELECTED is the one the page is about. */
export function stripMarks(series: ChartSeriesInput | undefined) {
  const points = present(series)
  const [lo, hi] = extent(points.map((p) => p.y))
  return points.map((p) => ({ label: pointName(p), value: p.y, at: round(place(p.y, lo, hi)), selected: p.group === 'SELECTED' })).toSorted((a, b) => a.value - b.value)
}

/**
 * A hundred squares for one whole. Parts are fractions of the whole (PERCENT) or counts of it; squares are handed out by largest remainder so they never exceed 100.
 * What no part covers is left empty.
 */
export function waffle(series: ChartSeriesInput | undefined) {
  const points = present(series).filter((p) => p.y >= 0).slice(0, WAFFLE_MAX_PARTS)
  const fraction = (series?.unit ?? 'COUNT') === 'PERCENT'
  const total = points.reduce((a, p) => a + p.y, 0)
  const whole = fraction ? Math.max(1, total) : total
  if (whole <= 0) return { parts: [], cells: [] as number[] }
  const exact = points.map((p) => (p.y / whole) * 100)
  const squares = exact.map(Math.floor)
  let spare = Math.round(exact.reduce((a, v) => a + v, 0)) - squares.reduce((a, v) => a + v, 0)
  for (const i of [...exact.keys()].toSorted((a, b) => (exact[b]! % 1) - (exact[a]! % 1))) if (spare > 0) { squares[i]!++; spare-- }
  const cells = squares.flatMap((n, i) => Array.from({ length: n }, () => i))
  while (cells.length < 100) cells.push(-1)
  return { parts: points.map((p, i) => ({ label: pointName(p), value: p.y, squares: squares[i]! })), cells }
}

/** Many series in little height: each is cut into bands on one shared scale and the bands are laid over one another, darker for higher. */
export function horizonRows(series: readonly ChartSeriesInput[]) {
  const top = Math.max(0, ...series.flatMap((s) => s.points.map((p) => (isNumber(p.y) ? Math.abs(p.y) : 0))))
  return series.map((s) => ({
    id: s.id,
    name: s.name,
    latest: present(s).at(-1)?.y ?? null,
    cells: s.points.map((p) => {
      if (!isNumber(p.y) || top === 0) return null
      const depth = (Math.abs(p.y) / top) * HORIZON_BANDS
      const band = Math.min(HORIZON_BANDS - 1, Math.floor(depth))
      return { band, fill: round(Math.min(1, depth - band)), below: p.y < 0 }
    }),
  }))
}

/** Places on a plain plane (no real map): `px` and `py` run from 0 to 100 and `y` is the state. */
export function sitePlaces(series: ChartSeriesInput | undefined) {
  return (series?.points ?? []).filter((p) => isNumber(p.px) && isNumber(p.py)).map((p) => ({ key: String(p.x), label: pointName(p), x: p.px!, y: p.py!, state: stateOf(p.y) }))
}

/** A series a floor, a point a bed or room: `group` is its unit and `y` its state. */
export function roomFloors(series: readonly ChartSeriesInput[]) {
  return series.map((floor) => {
    const units = new Map<string, { label: string; state: ReturnType<typeof stateOf> }[]>()
    for (const p of floor.points) {
      const unit = p.group ?? String(p.x)
      units.set(unit, [...(units.get(unit) ?? []), { label: pointName(p), state: stateOf(p.y) }])
    }
    return { id: floor.id, name: floor.name, units: [...units].map(([code, beds]) => ({ code, beds })) }
  })
}

/** Tasks on one time scale (`low` to `high`, in days). The server marks the chain that sets the end date with the group CRITICAL; `links` are what each waits for. */
export function pathTasks(series: ChartSeriesInput | undefined) {
  const points = (series?.points ?? []).filter((p) => isNumber(p.low) && isNumber(p.high))
  const [first, last] = extent(points.flatMap((p) => [p.low, p.high]))
  const names = new Map(points.map((p) => [String(p.x), pointName(p)]))
  return {
    first,
    last,
    tasks: points.map((p) => ({
      key: String(p.x), label: pointName(p), from: p.low!, to: p.high!, critical: p.group === 'CRITICAL', state: stateOf(p.y),
      after: (p.links ?? []).map((l) => names.get(l.to) ?? l.to),
      left: round(place(p.low!, first, last)), width: round(Math.max(0.015, place(p.high!, first, last) - place(p.low!, first, last))),
    })),
  }
}

/**
 * Steps work actually took: `y` is how many passed through, `size` the typical days there and `links` where it went next, with how many.
 * Columns come from the longest way to reach a step; a link that goes back is kept in the list but does not move a step.
 */
export function processMap(series: ChartSeriesInput | undefined) {
  const points = series?.points ?? []
  const keys = points.map((p) => String(p.x))
  const column = new Map(keys.map((k) => [k, 0]))
  for (let pass = 0; pass < keys.length; pass++) {
    points.forEach((p, i) => {
      for (const l of p.links ?? []) {
        const to = keys.indexOf(l.to)
        if (to > i) column.set(l.to, Math.max(column.get(l.to)!, column.get(keys[i]!)! + 1))
      }
    })
  }
  const used = new Map<number, number>()
  const nodes = points.map((p, i) => {
    const col = column.get(keys[i]!)!
    const row = used.get(col) ?? 0
    used.set(col, row + 1)
    return { key: keys[i]!, label: pointName(p), count: isNumber(p.y) ? p.y : null, days: isNumber(p.size) ? p.size : null, col, row }
  })
  const top = Math.max(0, ...points.flatMap((p) => (p.links ?? []).map((l) => l.value ?? 0)))
  const edges = points.flatMap((p, i) => (p.links ?? []).flatMap((l) => {
    const to = keys.indexOf(l.to)
    return to < 0 ? [] : [{ from: nodes[i]!, to: nodes[to]!, value: l.value ?? null, weight: top > 0 ? round((l.value ?? 0) / top) : 0, back: to <= i }]
  }))
  return { nodes, edges, columns: Math.max(1, ...nodes.map((n) => n.col + 1)), rows: Math.max(1, ...used.values()) }
}

export interface TreeNode { key: string; label: string; value: number | null; unit: string; related: boolean; children: TreeNode[] }
/** A figure and what makes it up: `links` are a node's parts; a link marked `related` is associated, not part of the sum. The first point is the root. */
export function metricTree(series: ChartSeriesInput | undefined): TreeNode | null {
  const points = series?.points ?? []
  const byKey = new Map(points.map((p) => [String(p.x), p]))
  const unit = series?.unit ?? 'COUNT'
  const build = (p: ChartPointInput, related: boolean, seen: ReadonlySet<string>): TreeNode => ({
    key: String(p.x), label: pointName(p), value: isNumber(p.y) ? p.y : null, unit, related,
    children: (p.links ?? []).flatMap((l) => {
      const child = byKey.get(l.to)
      return child && !seen.has(l.to) ? [build(child, l.related === true, new Set([...seen, l.to]))] : []
    }),
  })
  return points[0] ? build(points[0], false, new Set([String(points[0].x)])) : null
}

export const hourText = (hour: number): string => `${String(Math.floor(hour)).padStart(2, '0')}:${String(Math.round((hour % 1) * 60)).padStart(2, '0')}`

/** A row a person, crew or room; each block runs from `low` to `high` hours of one day and `y` is its state. */
export function scheduleRows(series: readonly ChartSeriesInput[]) {
  const [first, last] = extent(series.flatMap((s) => s.points.flatMap((p) => [p.low, p.high])))
  return {
    first,
    last,
    rows: series.map((s) => ({
      id: s.id,
      name: s.name,
      blocks: s.points.filter((p) => isNumber(p.low) && isNumber(p.high)).map((p) => ({
        key: String(p.x), label: pointName(p), from: p.low!, to: p.high!, state: stateOf(p.y),
        left: round(place(p.low!, first, last)), width: round(Math.max(0.02, place(p.high!, first, last) - place(p.low!, first, last))),
      })),
    })),
  }
}

function flatten(node: TreeNode, depth: number, out: string[][]): string[][] {
  out.push([`${'– '.repeat(depth)}${node.label}`, valueText(node.value, node.unit), depth === 0 ? 'Total' : node.related ? 'Related, not proven' : 'Part'])
  for (const child of node.children) flatten(child, depth + 1, out)
  return out
}

export function moreTable(kind: MoreFormKind, series: readonly ChartSeriesInput[]): FormTable {
  const first = series[0]
  const unit = unitOf(series)
  const value = (v: number | null) => valueText(v, unit)
  switch (kind) {
    case 'SURVIVAL': return { head: ['Cohort', 'Period', 'Still in place'], rows: survivalCurves(series).flatMap((c) => c.points.map((p) => [c.name, p.label, value(p.value)])) }
    case 'BOXPLOT': return { head: ['Group', 'Observations', 'Lowest', 'Lower quartile', 'Median', 'Upper quartile', 'Highest', 'Outliers'], rows: boxRows(first).map((r) => [r.label, valueText(r.n, 'COUNT'), value(r.low), value(r.q1), value(r.median), value(r.q3), value(r.high), r.outliers.map(value).join(', ') || 'None']) }
    case 'HISTOGRAM': return { head: ['Range', first?.name ?? 'Count'], rows: histogramBars(first).map((r) => [r.label, value(r.value)]) }
    case 'DUMBBELL': return { head: ['Item', series[0]?.name ?? 'First', series[1]?.name ?? 'Second'], rows: dumbbellRows(series).map((r) => [r.label, value(r.first), value(r.second)]) }
    case 'DIVERGING': return { head: ['Item', series[1] ? series[0]!.name : 'Below zero', series[1]?.name ?? 'Zero or above'], rows: divergingRows(series).map((r) => [r.label, value(r.left), value(r.right)]) }
    case 'BUMP': { const b = bumpLines(series); return { head: ['', ...b.cols], rows: b.lines.map((l) => [l.name, ...l.points.map((p) => (p ? String(p.rank) : NOT_AVAILABLE))]) } }
    case 'TORNADO': return { head: ['Assumption', series[0]?.name ?? 'Low case', 'Base', series[1]?.name ?? 'High case'], rows: tornadoRows(series).map((r) => [r.label, value(r.low), value(r.base), value(r.high)]) }
    case 'MARIMEKKO': return { head: ['Column', 'Part', 'Value', 'Share of column', 'Column share of all'], rows: marimekkoColumns(series).flatMap((c) => c.parts.map((p) => [c.label, p.name, value(p.value), valueText(p.height, 'PERCENT'), valueText(c.width, 'PERCENT')])) }
    case 'BUBBLE': return { head: ['Item', 'Across', 'Up', 'Size'], rows: bubbles(first).map((b) => [b.label, valueText(b.across, first?.xUnit ?? 'COUNT'), value(b.up), valueText(b.size, 'COUNT')]) }
    case 'PUNCHCARD': { const g = punchcard(series); return { head: ['', ...g.cols], rows: g.rows.map((r) => [r.name, ...r.cells.map((c) => value(c.value))]) } }
    case 'UPTIME': return { head: ['Item', 'Day', 'State'], rows: uptimeRows(series).flatMap((r) => r.days.map((d) => [r.name, d.date, d.state.word])) }
    case 'STRIP': return { head: ['Item', first?.name ?? 'Value'], rows: stripMarks(first).map((m) => [m.selected ? `${m.label} (selected)` : m.label, value(m.value)]) }
    case 'WAFFLE': return { head: ['Part', first?.name ?? 'Value', 'Squares of 100'], rows: waffle(first).parts.map((p) => [p.label, value(p.value), String(p.squares)]) }
    case 'HORIZON': { const cols = categories(series); return { head: ['', ...cols.map(String)], rows: series.map((s) => [s.name, ...cols.map((c) => value(s.points.find((p) => p.x === c)?.y ?? null))]) } }
    case 'SITEPLAN': return { head: ['Place', 'State'], rows: sitePlaces(first).map((p) => [p.label, p.state.word]) }
    case 'ROOMBOARD': return { head: ['Floor', 'Unit', 'Bed or room', 'State'], rows: roomFloors(series).flatMap((f) => f.units.flatMap((u) => u.beds.map((b) => [f.name, u.code, b.label, b.state.word]))) }
    case 'CRITICALPATH': return { head: ['Task', 'From', 'To', 'Waits for', 'Sets the end date', 'State'], rows: pathTasks(first).tasks.map((t) => [t.label, valueText(t.from, 'COUNT'), valueText(t.to, 'COUNT'), t.after.join(', ') || 'Nothing', t.critical ? 'Yes' : 'No', t.state.word]) }
    case 'PROCESSMAP': return { head: ['From', 'To', 'Times', 'Typical days at the start'], rows: processMap(first).edges.map((e) => [e.from.label, e.to.label, valueText(e.value, 'COUNT'), valueText(e.from.days, 'DAYS')]) }
    case 'METRICTREE': { const tree = metricTree(first); return { head: ['Figure', 'Value', 'How it joins'], rows: tree ? flatten(tree, 0, []) : [] } }
    case 'SCHEDULEBOARD': return { head: ['Who or what', 'Booking', 'From', 'To', 'State'], rows: scheduleRows(series).rows.flatMap((r) => r.blocks.map((b) => [r.name, b.label, hourText(b.from), hourText(b.to), b.state.word])) }
  }
}

export function moreSummary(kind: MoreFormKind, title: string, series: readonly ChartSeriesInput[]): string {
  const table = moreTable(kind, series)
  if (!table.rows.length) return `${title}. No values to show.`
  const lead = `${title}, ${/^[aeiou]/.test(MORE_NOUN[kind]) ? 'an' : 'a'} ${MORE_NOUN[kind]}.`
  if (kind === 'TORNADO') return `${lead} ${tornadoRows(series)[0]!.label} moves the result most.`
  if (kind === 'CRITICALPATH') return `${lead} The end date depends on ${pathTasks(series[0]).tasks.filter((t) => t.critical).map((t) => t.label).join(', then ') || 'no marked chain'}.`
  if (kind === 'UPTIME' || kind === 'SITEPLAN' || kind === 'ROOMBOARD' || kind === 'SCHEDULEBOARD') {
    const bad = table.rows.filter((r) => r.at(-1) === 'Problem').length
    return `${lead} ${table.rows.length} entries, ${bad} with a problem. The table below lists them.`
  }
  return `${lead} ${table.rows.length} rows. The table below lists them.`
}
