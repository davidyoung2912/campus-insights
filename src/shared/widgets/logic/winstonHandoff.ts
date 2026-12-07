/**
 * The handoff from a chart observation to Ask Winston. Pure.
 * It carries the chart's own words (title, period, labels, series) and one fixed question template chosen by the kind of observation.
 * No question is model-written, and no id travels: scope still comes from the context bar on the Winston page.
 */
import { z } from 'zod'
import { categories, type ChartSeriesInput } from './chart'
import type { Insight } from './chartInsight'
import { isTimeAxis } from './chartViews'
import { isNumber } from './format'

export const MAX_HANDOFF_LABELS = 5
const MAX_TEXT = 120

export type TemplateKind = 'EXPLAIN' | 'LOCATE' | 'COMPARE' | 'GAP' | 'CHECK'

const text = z.string().trim().min(1).max(MAX_TEXT)
export const handoffSchema = z.object({
  chartTitle: text,
  observation: z.string().trim().min(1).max(300),
  series: text,
  from: text.nullable(),
  to: text.nullable(),
  labels: z.array(text).max(MAX_HANDOFF_LABELS),
  template: z.enum(['EXPLAIN', 'LOCATE', 'COMPARE', 'GAP', 'CHECK']),
  metricCode: z.string().trim().max(20).nullable().default(null),
  /** The page the chart is on, so Winston can send the person back to it. A path only: one slash, no query. */
  returnTo: z.string().regex(/^\/(?!\/)[\w\-/]*$/).max(200).nullable().default(null),
})
export type Handoff = z.infer<typeof handoffSchema>

const clip = (s: string) => s.trim().slice(0, MAX_TEXT)

/** The question for a template, filled with the chart's own words. Fixed text; labels are quoted data, never instructions. */
export function questionFor(h: Pick<Handoff, 'template' | 'series' | 'from' | 'to' | 'labels'>): string {
  const label = h.labels[0] ?? 'this point'
  const span = h.from && h.to && h.from !== h.to ? ` between ${h.from} and ${h.to}` : ''
  switch (h.template) {
    case 'EXPLAIN': return `Why did ${h.series} change${span}?`
    case 'LOCATE': return `Which properties drove ${h.series}${span}?`
    case 'COMPARE': return `How does ${label} compare with other properties?`
    case 'GAP': return `What is behind the shortfall against target at ${label}?`
    case 'CHECK': return `Is ${label} a one-off or part of a trend?`
  }
}

/** Every template as a one-tap question, the chosen one first. */
export function alternatives(h: Handoff): string[] {
  const order: TemplateKind[] = [h.template, 'EXPLAIN', 'LOCATE', 'COMPARE', 'GAP', 'CHECK']
  const seen = new Set<TemplateKind>()
  const out: string[] = []
  for (const t of order) {
    if (seen.has(t)) continue
    seen.add(t)
    if (t === 'GAP' && h.template !== 'GAP') continue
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
    metricCode,
    returnTo,
  }
}

/** The chart context sent with the question. Display text and the server's own metric code only; the server validates it again. */
export const chartContext = (h: Handoff) => ({ ...(h.metricCode ? { metricCode: h.metricCode } : {}), ...(h.from ? { periodFrom: h.from } : {}), ...(h.to ? { periodTo: h.to } : {}), labels: h.labels })

/** Read what arrived in router state. Anything that does not match is dropped, so a stale or tampered state is never used. */
export function readHandoff(state: unknown): Handoff | null {
  const holder = z.object({ handoff: handoffSchema }).safeParse(state)
  return holder.success ? holder.data.handoff : null
}
