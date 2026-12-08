/** Text forms of a chart for the clipboard and for file names. Pure. The picture export is in ui/chartImage.ts (it needs the page). */
import { categories, valueAt, type ChartSeriesInput } from './chart'
import { formatValue } from './format'

/** A file name stem from a chart title: lower case, letters and digits joined by hyphens, never empty. */
export function safeFileName(title: string, fallback = 'chart'): string {
  const stem = title.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 60)
  return stem || fallback
}

const cell = (t: string) => t.replace(/[\t\r\n]+/g, ' ')

/** The chart's numbers as tab-separated text (pastes into a spreadsheet as a table): one row per category, one column per series, a missing value written as "No value". */
export function seriesToTsv(series: readonly ChartSeriesInput[]): string {
  const cats = categories(series)
  const head = ['Period', ...series.map((s) => cell(s.name))]
  const rows = cats.map((c) => [cell(series.flatMap((s) => s.points).find((p) => p.x === c)?.label ?? String(c)), ...series.map((s) => { const v = valueAt(s, c); return v === null ? 'No value' : cell(formatValue(v, s.unit ?? 'COUNT')) })])
  return [head, ...rows].map((r) => r.join('\t')).join('\n')
}

export const tableToTsv = (head: readonly string[], rows: readonly (readonly string[])[]): string => [head, ...rows].map((r) => r.map(cell).join('\t')).join('\n')
