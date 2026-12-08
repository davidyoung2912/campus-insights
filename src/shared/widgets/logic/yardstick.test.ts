import { describe, expect, it } from 'vitest'
import type { KpiCardData } from '../../api/types'
import { kpiRoute, ownerName, standingSummary, worstFirst, yardstickBadge } from './yardstick'

const card = (key: string, statusCode?: 'ON_TRACK' | 'WATCH' | 'BEHIND' | 'NONE'): KpiCardData => ({
  key, title: key,
  metric: { code: key, label: key, unit: 'PERCENT', certificationStatus: 'CERTIFIED', definitionVersion: '1.0', ...(statusCode ? { yardstick: { sourceCode: 'TARGET', statusCode, text: '' } } : {}) },
})

describe('yardsticks', () => {
  const cards = [card('a', 'ON_TRACK'), card('b'), card('c', 'BEHIND'), card('d', 'WATCH'), card('e', 'BEHIND')]
  it('lists the worst first and keeps the dashboard’s order within a standing', () => {
    expect(worstFirst(cards).map((c) => c.key)).toEqual(['c', 'e', 'd', 'a', 'b'])
  })
  it('sums up the standings', () => {
    expect(standingSummary(cards)).toBe('2 behind, 1 to watch, 1 on track, 1 with no target')
    expect(standingSummary([card('a', 'ON_TRACK')])).toBe('1 on track')
  })
  it('has no badge when there is nothing to judge against', () => {
    expect(yardstickBadge(card('a', 'NONE').metric.yardstick)).toBeNull()
    expect(yardstickBadge(undefined)).toBeNull()
    expect(yardstickBadge(card('a', 'BEHIND').metric.yardstick)?.label).toBe('Behind')
  })
  it('words the owner and the address', () => {
    expect(ownerName('LEASING_MANAGER')).toBe('Leasing manager')
    expect(ownerName(undefined)).toBeNull()
    expect(kpiRoute('P3-001')).toBe('/kpi/P3-001')
  })
})
