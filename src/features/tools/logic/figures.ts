/** The words of the tools that read the figures on screen (`working`, `quote`, `brief`). Nothing is calculated here: every number came from the server. */
import type { KpiCardData, MetricValue } from '../../../shared/api/types'
import type { FigureStatus, PageFigures } from '../../../shared/tools/pageFigures'
import { formatDate, formatValue, formatVariance, isNumber, NOT_AVAILABLE, unavailableText } from '../../../shared/widgets/logic/format'
import type { RowTable } from '../../../shared/tools/pageRows'
import { cellText } from '../../../shared/widgets/logic/table'
import { trustFor, trustForCertification, worstTrust } from '../../../shared/widgets/logic/trust'

export const valueText = (m: MetricValue): string => (isNumber(m.value) ? m.displayValue || formatValue(m.value, m.unit) : NOT_AVAILABLE)

const count = new Intl.NumberFormat('en-US', { maximumFractionDigits: 2 })

/** The two sums behind a ratio. They are counts or amounts, so they are written as plain numbers, never with the ratio's own unit. */
export const partsText = (m: MetricValue): string | null => (isNumber(m.numerator) && isNumber(m.denominator) ? `${count.format(m.numerator)} divided by ${count.format(m.denominator)}` : null)

export interface WorkingLine {
  label: string
  value: string
}

export function workingFor(card: KpiCardData): WorkingLine[] {
  const m = card.metric
  const trust = trustForCertification(m.certificationStatus)
  const parts = partsText(m)
  const lines: WorkingLine[] = [{ label: 'Figure', value: valueText(m) }]
  if (!isNumber(m.value)) lines.push({ label: 'Why not available', value: unavailableText(m.unavailableReason) })
  if (parts) lines.push({ label: 'Worked out as', value: parts })
  if (isNumber(m.targetValue)) lines.push({ label: 'Target', value: formatValue(m.targetValue, m.unit) })
  if (isNumber(m.priorValue)) lines.push({ label: m.comparisonLabel ?? 'Prior', value: formatValue(m.priorValue, m.unit) })
  if (isNumber(m.variance)) lines.push({ label: m.comparisonLabel ? `Change against ${m.comparisonLabel}` : 'Change', value: formatVariance(m.variance, m.varianceUnit, m.unit) })
  lines.push({ label: 'Metric', value: `${m.code}, definition ${m.definitionVersion}` })
  lines.push({ label: 'Standing', value: `${trust.label}. ${trust.explain}` })
  if (m.freshness?.asOfUtc) lines.push({ label: 'As of', value: formatDate(m.freshness.asOfUtc) })
  return lines
}

/** The oldest as-of time among the page's data and its cards: the one that is safe to quote. */
export function asOfFor({ cards, statuses }: PageFigures): string | undefined {
  return [...statuses.map((s) => s.asOfUtc), ...cards.map((c) => c.metric.freshness?.asOfUtc)].filter((d): d is string => !!d).sort()[0]
}

export interface QuoteCheck {
  /** Nothing was flagged. */
  clear: boolean
  headline: string
  concerns: string[]
}

const NEEDS_A_WORD = new Set(['STALE', 'PARTIAL', 'UNCERTIFIED', 'UNAVAILABLE'])

export function quoteCheck(figures: PageFigures): QuoteCheck {
  const concerns: string[] = []
  const status: FigureStatus | undefined = figures.statuses.find((s) => s.dataStatus === worstTrustCode(figures.statuses))
  if (status && NEEDS_A_WORD.has(status.dataStatus)) concerns.push(`The page’s data is marked ${trustFor(status.dataStatus).label.toLowerCase()}. ${trustFor(status.dataStatus).explain}`)
  concerns.push(...new Set(figures.statuses.flatMap((s) => s.warnings)))
  for (const { title, metric: m } of figures.cards) {
    if (!isNumber(m.value)) concerns.push(`${title}: not available. ${unavailableText(m.unavailableReason)}`)
    else if (m.certificationStatus === 'PROVISIONAL' || m.certificationStatus === 'UNCERTIFIED') concerns.push(`${title}: ${m.certificationStatus.toLowerCase()}, not certified.`)
  }
  const illustrative = figures.cards.some((c) => c.metric.certificationStatus === 'ILLUSTRATIVE') || figures.statuses.some((s) => s.dataStatus === 'ILLUSTRATIVE')
  if (illustrative) concerns.push('Some figures are illustrative demo data and describe no real company.')
  return {
    clear: concerns.length === 0,
    headline: concerns.length === 0 ? 'Nothing on this page is flagged. Quote figures with their as-of date.' : 'Check these before you quote a figure from this page.',
    concerns,
  }
}

function worstTrustCode(statuses: readonly FigureStatus[]): string | undefined {
  const worst = worstTrust(statuses.map((s) => s.dataStatus)).label
  return statuses.find((s) => trustFor(s.dataStatus).label === worst)?.dataStatus
}

/** The page's headline figures as plain text, with the scope, the as-of date and the basis, ready to paste into a message or an agenda. */
/** Rows of each list a briefing carries; the rest are counted. */
export const BRIEF_ROWS = 10

export function briefingText(title: string, scope: string, figures: PageFigures, tables: readonly RowTable[] = []): string {
  const asOf = asOfFor(figures)
  const lines = [title === scope ? title : `${title}: ${scope}`, asOf ? `As of ${formatDate(asOf)}` : 'As-of date not stated', '']
  for (const { title: name, metric: m } of figures.cards) {
    const extra: string[] = []
    if (isNumber(m.value) && isNumber(m.variance)) extra.push(`${formatVariance(m.variance, m.varianceUnit, m.unit)}${m.comparisonLabel ? ` against ${m.comparisonLabel}` : ''}`)
    if (isNumber(m.targetValue)) extra.push(`target ${formatValue(m.targetValue, m.unit)}`)
    if (m.certificationStatus !== 'CERTIFIED') extra.push(trustForCertification(m.certificationStatus).label.toLowerCase())
    lines.push(`- ${name}: ${valueText(m)}${extra.length ? ` (${extra.join('; ')})` : ''}`)
  }
  for (const f of figures.plain ?? []) lines.push(`- ${f.label}: ${f.value}`)
  for (const t of tables) {
    const shown = t.rows.slice(0, BRIEF_ROWS)
    lines.push('', `${t.title} (${shown.length < t.total ? `first ${shown.length} of ${t.total}` : t.total}):`)
    for (const row of shown) lines.push(`- ${t.columns.map((c) => `${c.label}: ${cellText(c, row)}`).join('; ')}`)
  }
  lines.push('', 'Source: Campus Insights, synthetic demonstration data.')
  return lines.join('\n')
}
