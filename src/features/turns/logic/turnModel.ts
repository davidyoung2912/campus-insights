import type { ChartWidgetData, MaintenanceData, TurnBoardData, TurnItemData } from '../../../shared/api/types'

export const TURN_STAGES: readonly { code: string; label: string }[] = [
  { code: 'INSPECT', label: 'Inspect' }, { code: 'REPAIR', label: 'Repair' }, { code: 'PAINT', label: 'Paint' }, { code: 'CLEAN', label: 'Clean' },
  { code: 'FURNISH', label: 'Furnish' }, { code: 'SIGN_OFF', label: 'Sign off' }, { code: 'READY', label: 'Ready' },
]

export const riskLabel = (code: string): { text: string; tone: 'bad' | 'watch' | 'good' | 'neutral' } => {
  switch (code) {
    case 'LATE': return { text: 'Late', tone: 'bad' }
    case 'AT_RISK': return { text: 'At risk', tone: 'watch' }
    case 'READY': return { text: 'Ready', tone: 'good' }
    default: return { text: 'On track', tone: 'neutral' }
  }
}

const RANK: Record<string, number> = { LATE: 0, AT_RISK: 1, ON_TRACK: 2, READY: 3 }

/** A column per stage, worst first, then by move-in date. */
export const boardColumns = (items: readonly TurnItemData[], onlyRisk: boolean) =>
  TURN_STAGES.map((s) => ({
    ...s,
    items: items.filter((i) => i.stageCode === s.code && (!onlyRisk || i.riskCode === 'LATE' || i.riskCode === 'AT_RISK'))
      .sort((a, b) => (RANK[a.riskCode] ?? 9) - (RANK[b.riskCode] ?? 9) || a.moveInDate.localeCompare(b.moveInDate) || a.unitCode.localeCompare(b.unitCode)),
  }))

export const readyChart = (d: TurnBoardData): ChartWidgetData => ({
  widgetType: 'LINE',
  title: 'Ready units against move-ins',
  description: 'Move-ins due by each date, and units ready so far.',
  series: [
    { seriesId: 'due', name: 'Move-ins due', unit: 'COUNT', points: d.readyCurve.map((p) => ({ x: p.date, y: p.moveInsDue })) },
    { seriesId: 'ready', name: 'Units ready', unit: 'COUNT', points: d.readyCurve.flatMap((p) => (typeof p.ready === 'number' ? [{ x: p.date, y: p.ready }] : [])) },
  ],
  emptyMessage: 'No turns are planned.',
})

/** Repair cost by system, largest first, so the few systems that cost most read first. */
export function repairPareto(d: MaintenanceData): ChartWidgetData {
  const totals = new Map<string, number>()
  for (const e of d.equipment) totals.set(e.systemCode, (totals.get(e.systemCode) ?? 0) + e.repairCost)
  return {
    widgetType: 'BAR',
    title: 'Repair cost by system',
    description: `The last ${d.repairMonths ?? 24} months, largest first.`,
    series: [{ seriesId: 'cost', name: 'Repair cost', unit: 'CURRENCY', points: [...totals].sort((a, b) => b[1] - a[1]).map(([x, y]) => ({ x: titleWord(x), y })) }],
    emptyMessage: 'No repairs recorded.',
  }
}

export const replacementChart = (d: MaintenanceData): ChartWidgetData => ({
  widgetType: 'BAR',
  title: 'Replacement plan',
  description: 'Replacement cost of equipment reaching its expected life, by year. This year includes what is already past it.',
  series: [{ seriesId: 'plan', name: 'Replacement cost', unit: 'CURRENCY', points: d.replacementPlan.map((p) => ({ x: String(p.year), y: p.cost })) }],
})

export const titleWord = (code: string): string => code.charAt(0) + code.slice(1).toLowerCase().replace(/_/g, ' ')

/** The capital request raised from one item of equipment: its recorded cost, and a need-by date a year on. */
export function replacementRequest(e: { equipmentCode: string; replacementCost: number }, propertyId: string, asOf: string) {
  const needBy = `${Number(asOf.slice(0, 4)) + 1}${asOf.slice(4, 8)}01`
  return { propertyId, values: { propertyId, title: `Replace ${e.equipmentCode}`, amount: String(e.replacementCost), secondAmount: '0', choice: 'SYSTEM_RENEWAL', targetDate: needBy } }
}
