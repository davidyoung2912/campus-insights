/**
 * Show me on the special chart forms (docs/visual-pages-plan.md, VI6): fixed sentences over the drawn values, in text only. Problems and watch items for the state forms,
 * the highest and lowest where those read honestly, and nothing for the rest. No totals, no cause, no verdict. Pure.
 */
import type { ChartSeriesInput } from './chart'
import { MAX_INSIGHTS, type Insight } from './chartInsight'
import { controlPoints, paretoRows, timeline, type FormKind } from './forms'
import { dayText, pointName, stateOf, valueText } from './formsShared'
import { tornadoRows } from './formsMore'
import { isNumber } from './format'

/** Points whose `y` is a state code. */
const STATE_FORMS: readonly FormKind[] = ['STATUS', 'STACK', 'ROOMBOARD', 'SITEPLAN', 'UPTIME', 'SCHEDULEBOARD', 'CRITICALPATH']
/** Points whose `x` is the thing and whose label says how it stands. */
const NOTED: readonly FormKind[] = ['STATUS', 'STACK', 'ROOMBOARD']
/** Forms where a higher `y` of one unit is simply more, so naming the highest and lowest is true of the picture. */
const EXTREMES: readonly FormKind[] = ['HISTOGRAM', 'WAFFLE', 'DIVERGING', 'RANGE', 'GRID', 'HORIZON', 'PUNCHCARD', 'STRIP']

const said = (texts: readonly string[]): Insight[] => texts.slice(0, MAX_INSIGHTS).map((text) => ({ text, marks: [] }))

function stateTexts(kind: FormKind, series: readonly ChartSeriesInput[]): string[] {
  const found = series.flatMap((s) => s.points.flatMap((p) => {
    const state = stateOf(p.y)
    if (state.key !== 'bad' && state.key !== 'watch') return []
    const noted = NOTED.includes(kind)
    const name = [series.length > 1 ? s.name : '', noted ? String(p.x) : pointName(p)].filter(Boolean).join(', ')
    const note = noted && p.label && p.label !== String(p.x) ? p.label : state.word
    return [{ key: state.key, text: `${name}: ${note}.` }]
  }))
  return [...found.filter((f) => f.key === 'bad'), ...found.filter((f) => f.key === 'watch')].map((f) => f.text)
}

function extremeTexts(series: readonly ChartSeriesInput[]): string[] {
  const unit = series[0]?.unit ?? 'COUNT'
  if (series.some((s) => (s.unit ?? 'COUNT') !== unit)) return []
  const points = series.flatMap((s) => s.points.flatMap((p) => (isNumber(p.y) ? [{ name: [series.length > 1 ? s.name : '', pointName(p)].filter(Boolean).join(', '), y: p.y }] : [])))
  if (points.length < 2) return []
  const sorted = points.toSorted((a, b) => b.y - a.y)
  const top = sorted[0]!, low = sorted.at(-1)!
  if (top.y === low.y) return []
  return [`${top.name} is the highest shown, at ${valueText(top.y, unit)}.`, `${low.name} is the lowest shown, at ${valueText(low.y, unit)}.`]
}

function texts(kind: FormKind, series: readonly ChartSeriesInput[]): string[] {
  if (STATE_FORMS.includes(kind)) return stateTexts(kind, series)
  if (EXTREMES.includes(kind)) return extremeTexts(series)
  const first = series[0]
  const unit = first?.unit ?? 'COUNT'
  if (kind === 'CONTROL') return controlPoints(first).filter((p) => p.outside).reverse().map((p) => `${p.label} is outside the expected band, at ${valueText(p.value, unit)}.`)
  if (kind === 'PARETO') return paretoRows(first).slice(0, 3).map((r, i) => `${r.label} is ${['the largest', 'second', 'third'][i]}, at ${valueText(r.value, unit)}.`)
  if (kind === 'TORNADO') { const top = tornadoRows(series)[0]; return top ? [`${top.label} moves the result most.`] : [] }
  if (kind === 'TIMELINE') {
    const rows = timeline(first).rows
    if (rows.length === 0) return []
    const starts = rows.reduce((a, b) => (b.from < a.from ? b : a)), ends = rows.reduce((a, b) => (b.to > a.to ? b : a))
    return [`${starts.label} starts first, on ${dayText(starts.from)}.`, `${ends.label} ends last, on ${dayText(ends.to)}.`]
  }
  if (kind === 'WATERFALL') {
    const falls = (first?.points ?? []).flatMap((p) => (isNumber(p.y) && p.y < 0 ? [{ name: pointName(p), y: p.y }] : []))
    if (falls.length === 0) return []
    const worst = falls.reduce((a, b) => (b.y < a.y ? b : a))
    return [`${worst.name} is the largest step down, at ${valueText(worst.y, unit)}.`]
  }
  return []
}

export const formInsights = (kind: FormKind, series: readonly ChartSeriesInput[]): Insight[] => said(texts(kind, series))
