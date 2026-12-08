import { describe, expect, it } from 'vitest'
import type { MaintenanceData, TurnItemData } from '../../../shared/api/types'
import { boardColumns, repairPareto, titleWord } from './turnModel'

const item = (unitCode: string, riskCode: string, moveInDate: string) => ({ unitCode, riskCode, moveInDate, stageCode: 'PAINT' }) as TurnItemData

describe('turn model', () => {
  it('puts late units first and can show only the ones in trouble', () => {
    const items = [item('c', 'ON_TRACK', '2026-12-05'), item('b', 'AT_RISK', '2026-12-09'), item('a', 'LATE', '2026-12-01')]
    expect(boardColumns(items, false).find((c) => c.code === 'PAINT')!.items.map((i) => i.unitCode)).toEqual(['a', 'b', 'c'])
    expect(boardColumns(items, true).find((c) => c.code === 'PAINT')!.items).toHaveLength(2)
    expect(boardColumns(items, false)).toHaveLength(7)
  })
  it('adds repair cost by system, largest first', () => {
    const chart = repairPareto({ equipment: [{ systemCode: 'ROOF', repairCost: 5 }, { systemCode: 'HVAC', repairCost: 4 }, { systemCode: 'HVAC', repairCost: 3 }] } as unknown as MaintenanceData)
    expect(chart.series[0]!.points).toEqual([{ x: 'Hvac', y: 7 }, { x: 'Roof', y: 5 }])
  })
  it('words a code', () => {
    expect(titleWord('SIGN_OFF')).toBe('Sign off')
  })
})
