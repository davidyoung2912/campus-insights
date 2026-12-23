import { describe, expect, it } from 'vitest'
import type { CrewJobData } from '../../../shared/api/types'
import { JOB_COLUMNS, jobRows } from './toolRows'

describe('app list rows', () => {
  it('carries only the columns, never a note or a person', () => {
    const job = { workOrderCode: 'WO-1', propertyName: 'Elm', categoryTitle: 'Plumbing', windowDate: '2026-12-24', windowLabel: 'Morning', stateLabel: 'Offered', summary: 'private', assignedTo: 'Sam' }
    const [row] = jobRows([job as unknown as CrewJobData])
    expect(Object.keys(row!)).toEqual(JOB_COLUMNS.map((c) => c.key))
  })
})
