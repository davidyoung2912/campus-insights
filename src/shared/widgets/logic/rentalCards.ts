import type { ForecastAnalysisData, KpiCardData, Meta, MetricResult, RenewalSummaryData, RentRealizationData } from '../../api/types'

/** The metrics shown as cards, in order. Renewal conversion and offer rate lead; rent realization follows. */
const RENEWAL_CODES = ['REN-005', 'REN-006'] as const
const RENT_CODES = ['LEA-016', 'LEA-017', 'LEA-018'] as const

const CERTIFICATION: Readonly<Record<Meta['dataStatus'], 'CERTIFIED' | 'PROVISIONAL' | 'ILLUSTRATIVE' | 'UNCERTIFIED'>> = {
  CURRENT: 'CERTIFIED', STALE: 'PROVISIONAL', PARTIAL: 'PROVISIONAL', UNCERTIFIED: 'UNCERTIFIED', UNAVAILABLE: 'UNCERTIFIED', ILLUSTRATIVE: 'ILLUSTRATIVE',
}

/** Shapes a server metric result as a card. Pure: the value, numerator and denominator are the server's; nothing is calculated here, and no value stays no value. */
export function metricCard(m: MetricResult, meta: Meta, subtitle?: string): KpiCardData {
  return {
    key: m.code.toLowerCase(),
    title: m.name,
    subtitle: m.value === undefined ? 'No value for this scope' : subtitle,
    metric: {
      code: m.code, label: m.name, unit: m.unit, value: m.value, numerator: m.numerator, denominator: m.denominator, unavailableReason: m.unavailableReason,
      certificationStatus: CERTIFICATION[meta.dataStatus], definitionVersion: meta.metricDefinitionVersion ?? '', trend: 'UNKNOWN',
    },
  }
}

const pick = (metrics: readonly MetricResult[], codes: readonly string[]) => codes.flatMap((c) => metrics.filter((m) => m.code === c))

export function renewalCards(d: RenewalSummaryData, meta: Meta): KpiCardData[] {
  return pick(d.metrics, RENEWAL_CODES).map((m) => metricCard(m, meta, m.numerator !== undefined && m.denominator !== undefined ? `${m.numerator} of ${m.denominator} beds` : undefined))
}

export function rentCards(d: RentRealizationData, meta: Meta): KpiCardData[] {
  return pick(d.metrics, RENT_CODES).map((m) => metricCard(m, meta, d.currencyCode))
}

/** FIN-014 and FIN-016..018 as cards; the subtitle keeps the server's own forecast basis beside the figures. */
export const forecastCards = (d: ForecastAnalysisData, meta: Meta): KpiCardData[] => d.metrics.map((m) => metricCard(m, meta, d.forecastBasis))
