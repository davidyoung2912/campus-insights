import { describe, expect, it } from 'vitest'
import type { ResidentCollectionsData } from '../../../shared/api/types'
import { curveChart, rollGrid, stageLabel } from './collectionsModel'

describe('collections model', () => {
  it('shades a roll row by its own total and says which way each cell moved', () => {
    const grid = rollGrid([{ fromBucketCode: '1_30', toBucketCode: 'CURRENT', accounts: 3 }, { fromBucketCode: '1_30', toBucketCode: '31_60', accounts: 1 }])
    expect(grid).toHaveLength(1)
    expect(grid[0]!.total).toBe(4)
    expect(grid[0]!.cells[0]).toMatchObject({ accounts: 3, share: 0.75, direction: 'better' })
    expect(grid[0]!.cells[2]).toMatchObject({ accounts: 1, direction: 'worse' })
  })
  it('leaves an unfinished window off the curve', () => {
    const chart = curveChart({ curve: [{ dueDate: '2026-12-01', billed: 1, toDatePercent: 70 }] } as unknown as ResidentCollectionsData)
    expect(chart.series.map((s) => s.points.length)).toEqual([0, 0, 1])
  })
  it('says when nothing has been done', () => {
    expect(stageLabel(undefined)).toBe('Not started')
  })
})
