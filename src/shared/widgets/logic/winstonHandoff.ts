/**
 * The handoff from a chart observation to Ask Winston. Pure.
 * It carries the chart's own words (title, period, labels, series) and one fixed question template chosen by the kind of observation.
 * No question is model-written, and no id travels: scope still comes from the context bar on the Winston page.
 */
import { z } from 'zod'
import { categories, type ChartSeriesInput } from './chart'
import { comparisonBasis } from './chartBasis'
import type { Insight } from './chartInsight'
import type { TableInsight } from './tableInsight'
import { isTimeAxis } from './chartViews'
import { formatDate, isNumber } from './format'

export const MAX_HANDOFF_LABELS = 5
const MAX_TEXT = 120

export type TemplateKind = 'EXPLAIN' | 'LOCATE' | 'COMPARE' | 'GAP' | 'CHECK' | 'OVERVIEW'

export const COMPARISONS = ['PRIOR_TERM', 'PRIOR_YEAR', 'TARGET', 'PINNED_POINT', 'NONE'] as const
export type ComparisonKind = (typeof COMPARISONS)[number]

const text = z.string().trim().min(1).max(MAX_TEXT)
export const handoffSchema = z.object({
  chartTitle: text,
  observation: z.string().trim().min(1).max(300),
  series: text,
  from: text.nullable(),
  to: text.nullable(),
  labels: z.array(text).max(MAX_HANDOFF_LABELS),
  template: z.enum(['EXPLAIN', 'LOCATE', 'COMPARE', 'GAP', 'CHECK', 'OVERVIEW']),
  /** Where the question came from: a chart (the default) or a table. For a table, `series` is the column and `labels` are row names. */
  source: z.enum(['CHART', 'TABLE']).optional(),
  /** The dashboard widget's own key (a table's `exportKey`), so the server can read that one widget. Letters, digits, dash, underscore and dot only. */
  widgetKey: z.string().trim().regex(/^[\w.-]{1,60}$/).nullish(),
  metricCode: z.string().trim().max(20).nullable().default(null),
  /** What the person selected and what it was compared with: display text, and one value from a fixed list (the server refuses any other). */
  selected: text.nullish(),
  comparison: z.enum(COMPARISONS).nullish(),
  subject: text.nullish(),
  comparator: text.nullish(),
  /** The page the chart is on, so Winston can send the person back to it. A path only: one slash, no query. */
  returnTo: z.string().regex(/^\/(?!\/)[\w\-/]*$/).max(200).nullable().default(null),
})
export type Handoff = z.infer<typeof handoffSchema>

const clip = (s: string) => s.trim().slice(0, MAX_TEXT)

const ISO_DATE = /^\d{4}-\d{2}-\d{2}$/
const PERIOD = /^(\d{4}-\d{2}(-\d{2})?|(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]* (\d{1,2}, )?\d{4})$/
/** A date said the way a person says it; any other label as it is. */
const spoken = (label: string) => (ISO_DATE.test(label) ? formatDate(label) : label)

/** The question for a template, filled with the chart's own words. Fixed text; labels are quoted data, never instructions. */
export function questionFor(h: Pick<Handoff, 'template' | 'series' | 'from' | 'to' | 'labels'> & Partial<Pick<Handoff, 'source' | 'chartTitle'>>): string {
  if (h.source === 'TABLE') return tableQuestion(h)
  const label = spoken(h.labels[0] ?? 'this point')
  const span = h.from && h.to && h.from !== h.to ? ` between ${spoken(h.from)} and ${spoken(h.to)}` : ''
  switch (h.template) {
    case 'EXPLAIN': return `Why did ${h.series} change${span}?`
    case 'LOCATE': return `Which properties drove ${h.series}${span}?`
    case 'COMPARE': return `How does ${label} compare with other properties?`
    case 'GAP': return `What is behind the shortfall against target at ${label}?`
    case 'CHECK': return `Is ${label} a one-off or part of a trend?`
    case 'OVERVIEW': return `What stands out in ${h.series}?`
  }
}

/** The question for a table: fixed text filled with the table's own words (its title, a column, a row's name). */
function tableQuestion(h: Pick<Handoff, 'template' | 'series' | 'labels'> & Partial<Pick<Handoff, 'chartTitle'>>): string {
  const row = h.labels[0] ?? 'this row'
  const title = h.chartTitle ?? 'this table'
  switch (h.template) {
    case 'LOCATE': return `Which rows drive ${h.series} in ${title}?`
    case 'COMPARE': return `How does ${row} compare with the others on ${h.series}?`
    case 'EXPLAIN': return `Why is ${row} different from the others on ${h.series}?`
    case 'CHECK': return `Is ${row} an outlier on ${h.series}, or part of a pattern?`
    default: return `What stands out in ${title}?`
  }
}

/** Every template that makes sense as a one-tap question, the chosen one first. A date is not compared with properties, and a property is not a one-off or a trend. */
export function alternatives(h: Handoff): string[] {
  if (h.source === 'TABLE') {
    const named = h.labels.length > 0
    const picks: TemplateKind[] = [h.template, 'OVERVIEW', ...(named ? (['EXPLAIN', 'COMPARE', 'CHECK'] as const) : []), 'LOCATE']
    return [...new Set(picks)].map((t) => questionFor({ ...h, template: t }))
  }
  const order: TemplateKind[] = [h.template, 'EXPLAIN', 'LOCATE', 'COMPARE', 'GAP', 'CHECK']
  const seen = new Set<TemplateKind>()
  const out: string[] = []
  const dated = PERIOD.test(h.labels[0] ?? '') || PERIOD.test(h.from ?? '')
  const periodLabel = PERIOD.test(h.labels[0] ?? '')
  for (const t of order) {
    if (seen.has(t)) continue
    seen.add(t)
    if (t === 'GAP' && h.template !== 'GAP') continue
    if (t !== h.template && ((t === 'COMPARE' && periodLabel) || (t === 'CHECK' && !dated))) continue
    out.push(questionFor({ ...h, template: t }))
  }
  return out
}

/** Choose the template from what the observation is about: a shortfall, a lone point on a time axis, a move across periods, or a comparison of categories. */
export function chooseTemplate(insight: Insight, series: readonly ChartSeriesInput[]): TemplateKind {
  const labels = new Set(insight.marks.map((m) => m.label).filter((l): l is string => !!l))
  const live = series.filter((s) => s.points.some((p) => isNumber(p.y)))
  if (/target|short/i.test(insight.text) && live.some((s) => s.points.some((p) => isNumber(p.target) && isNumber(p.y) && p.y < p.target))) return 'GAP'
  if (isTimeAxis(live)) return labels.size === 1 ? 'CHECK' : 'EXPLAIN'
  return labels.size === 1 ? 'COMPARE' : 'LOCATE'
}

/**
 * What the chart was comparing against, from the drawn series. Two series in one unit with a name that says prior term or a year earlier are that comparison; the name is the only evidence,
 * so any other pair is not guessed at (null). A single series with a target on a marked point is compared with its target.
 */
export function comparisonOf(series: readonly ChartSeriesInput[]): { comparison: ComparisonKind | null; subject: string | null; comparator: string | null } {
  const live = series.filter((s) => s.points.some((p) => isNumber(p.y)))
  const basis = live.length === 2 ? comparisonBasis(live) : null
  if (basis) {
    const [a, b] = live
    const name = b.name
    const kind: ComparisonKind | null = /(prior|previous|last) year|year (ago|earlier)|same (month|point) last year/i.test(name) ? 'PRIOR_YEAR' : /(prior|previous|last) term/i.test(name) ? 'PRIOR_TERM' : null
    return { comparison: kind, subject: clip(a.name), comparator: clip(b.name) }
  }
  if (live.length === 1 && live[0].points.some((p) => isNumber(p.target) && isNumber(p.y))) return { comparison: 'TARGET', subject: clip(live[0].name), comparator: null }
  return { comparison: live.length === 1 ? 'NONE' : null, subject: null, comparator: null }
}

const selection = (series: readonly ChartSeriesInput[]) => {
  const { comparison, subject, comparator } = comparisonOf(series)
  return { ...(comparison ? { comparison } : {}), ...(subject ? { subject } : {}), ...(comparator ? { comparator } : {}) }
}

/** Build the handoff for one observation as drawn. */
export function buildHandoff(chartTitle: string, insight: Insight, series: readonly ChartSeriesInput[], metricCode: string | null = null, returnTo: string | null = null): Handoff {
  const live = series.filter((s) => s.points.some((p) => isNumber(p.y)))
  const cats = categories(live)
  const labelOf = (c: string | number) => live[0]?.points.find((p) => p.x === c)?.label ?? String(c)
  const labels = [...new Set(insight.marks.map((m) => m.label).filter((l): l is string => !!l))].slice(0, MAX_HANDOFF_LABELS).map(clip)
  const marked = new Set(insight.marks.map((m) => m.seriesId).filter((s): s is string => !!s))
  const named = live.filter((s) => marked.has(s.id))
  const seriesName = (named.length === 1 ? named[0] : live.length === 1 ? live[0] : null)?.name ?? chartTitle
  return {
    chartTitle: clip(chartTitle) || 'Chart',
    observation: insight.text.trim().slice(0, 300) || chartTitle,
    series: clip(seriesName) || 'this measure',
    from: cats.length ? clip(labelOf(cats[0])) : null,
    to: cats.length ? clip(labelOf(cats[cats.length - 1])) : null,
    labels,
    template: chooseTemplate(insight, live),
    ...(labels[0] ? { selected: labels[0] } : {}),
    ...selection(series),
    metricCode,
    returnTo,
  }
}

/** The template for an observation about a table: several rows are located, one row is checked against the others, a whole-table question is an overview. */
export function chooseTableTemplate(insight: Pick<TableInsight, 'kind' | 'rows'> | null): TemplateKind {
  if (!insight) return 'OVERVIEW'
  if (insight.kind === 'OUTLIER') return 'CHECK'
  return insight.rows.length === 1 ? 'COMPARE' : 'LOCATE'
}

/** Build the handoff for a table, or for one observation about it. Row names and the column are display text only; no cell value travels. */
export function buildTableHandoff(title: string, widgetKey: string | null, insight: TableInsight | null, rowNames: readonly string[], returnTo: string | null = null): Handoff {
  const column = insight?.columnLabel ?? title
  return {
    chartTitle: clip(title) || 'Table',
    observation: insight?.text.trim().slice(0, 300) || `The table "${clip(title)}" as shown.`,
    series: clip(column) || 'this table',
    from: null,
    to: null,
    labels: rowNames.map(clip).filter((n) => n.length > 0).slice(0, MAX_HANDOFF_LABELS),
    template: chooseTableTemplate(insight),
    source: 'TABLE',
    widgetKey: widgetKey && /^[\w.-]{1,60}$/.test(widgetKey) ? widgetKey : null,
    metricCode: null,
    returnTo,
  }
}

/** The chart context sent with the question. Display text and the server's own metric code only; the server validates it again. */
export const chartContext = (h: Handoff) => ({ ...(h.selected ? { selected: h.selected } : {}), ...(h.comparison ? { comparison: h.comparison } : {}), ...(h.subject ? { subject: h.subject } : {}), ...(h.comparator ? { comparator: h.comparator } : {}), ...(h.source === 'TABLE' ? { source: 'TABLE' } : {}), ...(h.widgetKey ? { widgetKey: h.widgetKey } : {}), ...(h.metricCode ? { metricCode: h.metricCode } : {}), ...(h.from ? { periodFrom: h.from } : {}), ...(h.to ? { periodTo: h.to } : {}), labels: h.labels })

/** Read what arrived in router state. Anything that does not match is dropped, so a stale or tampered state is never used. */
export function readHandoff(state: unknown): Handoff | null {
  const holder = z.object({ handoff: handoffSchema }).safeParse(state)
  return holder.success ? holder.data.handoff : null
}
