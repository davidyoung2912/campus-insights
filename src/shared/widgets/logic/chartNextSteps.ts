/**
 * Drill-down and suggested next steps for one observation (an Insight) on a chart. Pure.
 * `contributors` lists the drawn points the observation is about, ranked; `nextSteps` turns the same drawn numbers into up to MAX_STEPS suggestions by fixed rules.
 * A step is a suggestion, never a finding: it does not say what caused a change, and it does not say a rise or fall is good or bad (the chart does not know which way is favourable).
 */
import { categories, valueAt, type ChartSeriesInput } from './chart'
import { isMarked, type Insight, type Mark } from './chartInsight'
import { isAdditive, isTimeAxis } from './chartViews'
import { formatValue, formatVariance, isNumber } from './format'

export const MAX_CONTRIBUTORS = 6
export const MAX_STEPS = 3
/** In-app places a step can lead to (all exist as routes). */
export const ASSISTANT_ROUTE = '/me/assistant'
export const WORK_ROUTE = '/work'

export interface Contributor { label: string; series: string; value: string; change: string | null; share: string | null; route?: string; weight: number }

const labelOf = (s: ChartSeriesInput, c: string | number) => s.points.find((p) => p.x === c)?.label ?? String(c)

/** The points an observation is about. On a time axis each row shows the change from the period before it; otherwise, for an additive unit, its share of that series' total. Largest first, at most MAX_CONTRIBUTORS. No marks, no rows. */
export function contributors(series: readonly ChartSeriesInput[], marks: readonly Mark[]): Contributor[] {
  if (marks.length === 0) return []
  const live = series.filter((s) => s.points.some((p) => isNumber(p.y)))
  const cats = categories(live)
  const time = isTimeAxis(live)
  const rows: Contributor[] = []
  for (const s of live) {
    const unit = s.unit ?? 'COUNT'
    const total = isAdditive(unit) ? cats.reduce<number>((a, c) => a + Math.max(0, valueAt(s, c) ?? 0), 0) : 0
    cats.forEach((c, i) => {
      const v = valueAt(s, c)
      const label = labelOf(s, c)
      if (v === null || !isMarked(marks, label, s.id)) return
      let prev: number | null = null
      for (let k = i - 1; k >= 0 && prev === null; k--) prev = valueAt(s, cats[k])
      const delta = time && prev !== null ? v - prev : null
      const share = !time && total > 0 && v >= 0 ? v / total : null
      rows.push({
        label, series: s.name, value: formatValue(v, unit),
        change: delta === null ? null : formatVariance(delta, undefined, unit),
        share: share === null ? null : formatValue(share, 'PERCENT'),
        route: s.points.find((p) => p.x === c)?.route,
        weight: delta !== null ? Math.abs(delta) : v,
      })
    })
  }
  return rows.sort((a, b) => b.weight - a.weight).slice(0, MAX_CONTRIBUTORS)
}

export type StepKind = 'route' | 'ask' | 'work' | 'note'
export interface NextStep { kind: StepKind; label: string; text: string; route?: string }

const inApp = (r?: string) => (r && /^\/(?!\/)/.test(r) ? r : undefined)

/** Suggested next steps for an observation, most specific first: open what it is about, look at the part that moved most, check a shortfall against target, treat a lone peak with care, check data gaps, then Ask Winston. */
export function nextSteps(insight: Insight, series: readonly ChartSeriesInput[]): NextStep[] {
  const out: NextStep[] = []
  const live = series.filter((s) => s.points.some((p) => isNumber(p.y)))
  const cats = categories(live)
  const marked = contributors(live, insight.marks.length ? insight.marks : [])
  const seen = new Set<string>()
  for (const m of marked) {
    const route = inApp(m.route)
    if (route && !seen.has(route) && seen.size < 2) { seen.add(route); out.push({ kind: 'route', label: `Open ${m.label}`, text: `See what sits behind ${m.label}.`, route }) }
  }
  const short = live.flatMap((s) => cats.flatMap((c) => {
    const p = s.points.find((q) => q.x === c)
    return p && isNumber(p.y) && isNumber(p.target) && p.y < p.target && isMarked(insight.marks, labelOf(s, c), s.id) ? [{ s, label: labelOf(s, c), gap: p.target - p.y }] : []
  }))
  if (short.length) {
    const worst = short.reduce((a, b) => (b.gap > a.gap ? b : a))
    out.push({ kind: 'work', label: 'Log a follow-up action', text: `${worst.s.name} is ${formatValue(worst.gap, worst.s.unit ?? 'COUNT')} under target at ${worst.label}. If it needs follow-up, record an action in Work.`, route: WORK_ROUTE })
  }
  const movers = live.length > 1 ? marked.filter((m) => m.change !== null) : []
  if (movers.length > 1 && marked[0].change !== null) out.push({ kind: 'note', label: 'Start with the biggest mover', text: `${marked[0].series} moved most at ${marked[0].label} (${marked[0].change}). Look there first.` })
  const labels = new Set(insight.marks.map((m) => m.label).filter((l): l is string => !!l))
  if (labels.size === 1 && live.length === 1 && isTimeAxis(live)) {
    const [one] = [...labels]
    out.push({ kind: 'note', label: 'Check for a one-off', text: `Look at the periods either side of ${one} before treating it as a trend.` })
  }
  if (insight.marks.length === 0 && /no value|gap/i.test(insight.text)) out.push({ kind: 'note', label: 'Check the data first', text: 'Check the as-of time and data status at the top of the page before acting on a gap.' })
  out.push({ kind: 'ask', label: 'Ask Winston', text: 'Ask Winston to explain this with the governed figures behind it.', route: ASSISTANT_ROUTE })
  return out.slice(0, MAX_STEPS)
}
