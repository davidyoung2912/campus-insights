import type { ChartWidgetData, ResidentCollectionsData } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'
import { formatValue } from '../../../shared/widgets/logic/format'

export const BUCKETS = ['CURRENT', '1_30', '31_60', '61_90', '90_PLUS'] as const
export const BUCKET_LABEL: Record<string, string> = { CURRENT: 'Current', '1_30': '1 to 30 days', '31_60': '31 to 60 days', '61_90': '61 to 90 days', '90_PLUS': 'Over 90 days' }

export const STAGES: readonly { value: string; label: string }[] = [
  { value: 'REMINDER', label: 'Reminder sent' },
  { value: 'GUARANTOR', label: 'Guarantor contacted' },
  { value: 'PLAN', label: 'Payment plan' },
  { value: 'ESCALATED', label: 'Escalated' },
  { value: 'CLOSED', label: 'Closed' },
]
export const stageLabel = (code: string | null | undefined): string => (code ? STAGES.find((s) => s.value === code)?.label ?? code : 'Not started')

export const WRITE_OFF_REASONS: readonly { value: string; label: string }[] = [
  { value: 'UNCOLLECTABLE', label: 'Cannot be collected' },
  { value: 'DISPUTE_UPHELD', label: 'Dispute upheld' },
  { value: 'SMALL_BALANCE', label: 'Small balance' },
  { value: 'BILLING_ERROR', label: 'Billing error' },
]

export interface RollCell { from: string; to: string; accounts: number; share: number; direction: 'better' | 'same' | 'worse' }

/** The roll grid: a row per bucket 30 days ago, each cell the accounts now in a bucket. The share shades the cell within its row. */
export function rollGrid(rates: ResidentCollectionsData['rollRates']): { from: string; total: number; cells: RollCell[] }[] {
  return BUCKETS.map((from, i) => {
    const row = rates.filter((r) => r.fromBucketCode === from)
    const total = row.reduce((n, r) => n + r.accounts, 0)
    const cells = BUCKETS.map((to, j): RollCell => {
      const accounts = row.find((r) => r.toBucketCode === to)?.accounts ?? 0
      return { from, to, accounts, share: total ? accounts / total : 0, direction: j > i ? 'worse' : j < i ? 'better' : 'same' }
    })
    return { from, total, cells }
  }).filter((r) => r.total > 0)
}

export const agingChart = (d: ResidentCollectionsData): ChartWidgetData => ({
  widgetType: 'BAR',
  title: 'Open balance by age',
  description: 'Each account sits in the bucket of its oldest open charge.',
  series: [{ seriesId: 'open', name: 'Open balance', unit: 'CURRENCY', points: d.aging.map((a) => ({ x: BUCKET_LABEL[a.bucketCode] ?? a.bucketCode, y: a.amount })) }],
})

export const curveChart = (d: ResidentCollectionsData): ChartWidgetData => {
  const series = (seriesId: string, name: string, pick: (c: ResidentCollectionsData['curve'][number]) => number | null | undefined) => ({
    seriesId, name, unit: 'PERCENT',
    points: d.curve.flatMap((c) => { const y = pick(c); return typeof y === 'number' ? [{ x: c.dueDate, y: y / 100 }] : [] }),
  })
  return {
    widgetType: 'LINE',
    title: 'Rent collection curve',
    description: 'Share of each month’s rent collected. A window that has not finished is left out.',
    series: [series('d5', 'Within 5 days', (c) => c.byDay5Percent), series('d30', 'Within 30 days', (c) => c.byDay30Percent), series('now', 'To date', (c) => c.toDatePercent)],
  }
}

/** The roll grid as flows (docs/visual-pages-plan.md, VI2): where accounts were 30 days ago to where they are now. An empty move makes no link. */
export const rollChart = (d: ResidentCollectionsData): ChartWidgetData => ({
  widgetType: 'SANKEY',
  title: 'Where balances moved in 30 days',
  description: 'Accounts by the bucket they were in, flowing to the bucket they are in now.',
  series: BUCKETS.flatMap((to) => {
    const points = BUCKETS.flatMap((from) => d.rollRates
      .filter((r) => r.fromBucketCode === from && r.toBucketCode === to && r.accounts > 0)
      .map((r) => ({ x: `Was ${BUCKET_LABEL[from]}`, y: r.accounts })))
    return points.length ? [{ seriesId: to, name: `Now ${BUCKET_LABEL[to]}`, unit: 'COUNT', points }] : []
  }),
  emptyMessage: 'No movement recorded.',
})

/** Promised payments by date, broken ones by the server's flag. Only the accounts in the list to chase, which may be the largest ones alone. */
export function promisePicture(d: ResidentCollectionsData): PictureData {
  return {
    kind: 'calendar',
    title: d.worklistTotal > d.worklist.length ? 'Promised payments among the largest accounts' : 'Promised payments',
    today: d.asOfDate,
    marks: d.worklist.flatMap((a) => a.promiseDate ? [{
      id: a.accountId, label: `${a.accountCode}, ${a.unitCode}`, date: a.promiseDate,
      ...(a.promiseBroken ? { state: 'bad' as const, stateText: 'Broken' } : { state: 'next' as const, stateText: 'Promised' }),
      ...(typeof a.promiseAmount === 'number' ? { valueText: formatValue(a.promiseAmount, 'CURRENCY') } : {}),
    }] : []),
  }
}
