/** Asking in words and Where to look: a spec from the server as an analysis on screen, and a card said in a sentence. Nothing is calculated here. */
import type { DataScopeAnalysisSpec, DataScopeLimits, DataScopeLookCard } from '../../../shared/api/types'
import { formatValue } from '../../../shared/widgets/logic/format'
import { readAnalysis, writeAnalysis, type Analysis } from './spec'
import type { Dataset } from './types'

/** A spec as the screen holds it, read through the address so anything the screen cannot carry is dropped. Null when the person has no such dataset. */
export function fromSpec(spec: DataScopeAnalysisSpec, datasets: readonly Dataset[], limits: DataScopeLimits): Analysis | null {
  const d = datasets.find((x) => x.code === spec.dataset)
  if (!d) return null
  const address = writeAnalysis({
    dataset: d.code,
    rows: spec.rows ?? [],
    columns: spec.columns ?? [],
    measures: spec.measures,
    filters: (spec.filters ?? []).map((f) => ({ dimension: f.dimension, values: f.values, exclude: f.exclude })),
    basis: spec.period?.basis ?? undefined,
    from: spec.period?.from ?? undefined,
    to: spec.period?.to ?? undefined,
    sort: spec.sort?.measure ? { measure: spec.sort.measure, direction: spec.sort.direction === 'ASC' ? 'ASC' : 'DESC' } : undefined,
    compare: spec.compare ?? undefined,
    lens: spec.lens ?? undefined,
    asOf: spec.asOfDate ?? undefined,
    view: 'table',
  })
  return readAnalysis(address, d, limits)
}

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
export const monthText = (month: string): string => `${MONTHS[Number(month.slice(5, 7)) - 1] ?? ''} ${month.slice(0, 4)}`.trim()

export const LOOK_TITLES: Readonly<Record<string, string>> = { GAP: 'Largest gap between properties', CHANGE: 'Largest change on the year before', RUN: 'Longest run' }

/** Says where to look, never why. */
export function lookText(card: DataScopeLookCard): string {
  const value = formatValue(card.value, card.unit)
  const other = formatValue(card.other, card.unit)
  const figure = card.measureLabel.toLowerCase()
  if (card.kind === 'CHANGE') return `${card.label}: ${figure} ${value}, against ${other} a year before.`
  if (card.kind === 'RUN') {
    const way = card.direction === 'UP' ? 'risen' : 'fallen'
    return `${card.label}: ${figure} has ${way} ${card.months} months in a row, from ${other} in ${monthText(card.fromMonth ?? '')} to ${value} in ${monthText(card.toMonth ?? '')}.`
  }
  return `${card.label}: ${figure} ${value}, where the middle property is at ${other}.`
}
