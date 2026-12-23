import type { ChartWidgetData, FloorPlanPricing, PricingData } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'
import { formatDate, formatValue, fromPercent } from '../../../shared/widgets/logic/format'

export const REASONS: readonly { value: string; label: string }[] = [
  { value: 'ABOVE_MARKET', label: 'Above the market' },
  { value: 'BELOW_MARKET', label: 'Below the market' },
  { value: 'SLOW_LEASING', label: 'Slow leasing' },
  { value: 'STRONG_DEMAND', label: 'Strong demand' },
  { value: 'COST_RECOVERY', label: 'Cost recovery' },
]

export const reasonLabel = (code: string): string => REASONS.find((r) => r.value === code)?.label ?? code

export const positionLabel = (code: string): { text: string; tone: 'bad' | 'watch' | 'good' | 'neutral' } => {
  switch (code) {
    case 'ABOVE_AND_SLOW': return { text: 'Above market, signing slowly', tone: 'bad' }
    case 'BELOW_AND_FAST': return { text: 'Below market, signing fast', tone: 'watch' }
    case 'IN_LINE': return { text: 'In line', tone: 'good' }
    default: return { text: 'Not enough data', tone: 'neutral' }
  }
}

/** The projection in words. It never turns "not enough to go on" into a number. */
export const sellOutText = (f: Pick<FloorPlanPricing, 'soldOutDate' | 'projectedFillPercent'>): string => {
  if (f.soldOutDate) return `Sold out about ${formatDate(f.soldOutDate)}`
  if (typeof f.projectedFillPercent === 'number') return `About ${formatValue(fromPercent(f.projectedFillPercent), 'PERCENT')} by move-in`
  return 'Too early to say'
}

/** Price against signing, one dot per floor plan. A plan missing either number has no dot rather than a zero. */
export const positionChart = (d: PricingData): ChartWidgetData => ({
  widgetType: 'SCATTER',
  title: 'Price against signing',
  description: `Each dot is a floor plan: how far its ${d.nextYearName} rate is above or below the surveyed average, against the share already signed.`,
  xAxisLabel: 'Above or below the market',
  yAxisLabel: 'Signed',
  series: [{ seriesId: 'plans', name: 'Floor plans', unit: 'PERCENT', points: d.floorPlans.flatMap((f) => (f.premiumPercent === undefined || f.premiumPercent === null || f.nextYearSignedPercent === undefined || f.nextYearSignedPercent === null ? [] : [{ x: f.premiumPercent / 100, y: f.nextYearSignedPercent / 100, label: f.floorPlanName }])) }],
  emptyMessage: 'No surveyed rents for this property.',
})

export const rateChart = (d: PricingData): ChartWidgetData => ({
  widgetType: 'BAR',
  title: 'Rate against surveyed rents',
  description: `Monthly rent per bed for ${d.nextYearName}.`,
  series: [
    { seriesId: 'ours', name: 'Our rate', unit: 'CURRENCY', points: d.floorPlans.flatMap((f) => (typeof f.nextRate === 'number' ? [{ x: f.floorPlanName, y: f.nextRate }] : [])) },
    { seriesId: 'market', name: 'Surveyed average', unit: 'CURRENCY', points: d.floorPlans.flatMap((f) => (typeof f.compAverage === 'number' ? [{ x: f.floorPlanName, y: f.compAverage }] : [])) },
  ],
})

/** Beds used against each programme's cap (docs/visual-pages-plan.md, VI2). Over cap is the server's flag. */
export const capGauge = (d: Pick<PricingData, 'concessions'>): PictureData => ({
  kind: 'gauge', title: 'Concession beds used against the cap', limitWord: 'cap',
  marks: d.concessions.map((c) => ({
    id: c.concessionId, label: c.programName, value: c.bedsUsed, valueText: `${c.bedsUsed} beds used`, target: c.bedCap, targetText: String(c.bedCap),
    ...(c.overCap ? { state: 'bad' as const, stateText: 'Over cap' } : c.statusCode === 'ENDED' ? { state: 'done' as const, stateText: 'Ended' } : { state: 'current' as const, stateText: 'Running' }),
  })),
})
