import { describe, expect, it } from 'vitest'
import type { CrewBatchData, CrewBatchUnitData } from '../../../shared/api/types'
import { batchTitle, crewsSummary, notReadyCount, progressText, readinessTone, stateTone } from './turnCrews'

const unit = (state: CrewBatchUnitData['state'], readiness: CrewBatchUnitData['readiness']): CrewBatchUnitData => ({ state, readiness } as CrewBatchUnitData)

describe('turn crews words', () => {
  it('tones states and readiness', () => {
    expect((['COMPLETE', 'REWORK', 'LATE', 'TODAY', 'PLANNED'] as const).map(stateTone)).toEqual(['good', 'bad', 'bad', 'warn', 'neutral'])
    expect((['READY', 'WAITING', 'PAST'] as const).map(readinessTone)).toEqual(['good', 'warn', 'neutral'])
  })
  it('names a batch by phase and place and says its progress', () => {
    expect(batchTitle({ phaseTitle: 'Paint', propertyName: 'Alder', buildingCode: 'A', floorNumber: 2 })).toBe('Paint: Alder, building A, floor 2')
    expect(progressText({ doneCount: 2, unitCount: 3, progressPercent: 67 })).toBe('2 of 3 done (67%)')
  })
  it('summarises the section', () => {
    expect(crewsSummary({ batches: [], openUnits: 0, reworkUnits: 0 })).toBe('No crew batches are planned at your properties.')
    expect(crewsSummary({ batches: [{} as CrewBatchData], openUnits: 4, reworkUnits: 0 })).toBe('4 units still to do.')
    expect(crewsSummary({ batches: [{} as CrewBatchData], openUnits: 1, reworkUnits: 2 })).toBe('1 unit still to do, 2 sent back for rework.')
  })
  it('counts units whose turn has not reached the phase', () => {
    expect(notReadyCount({ units: [unit('PENDING', 'WAITING'), unit('DONE', 'WAITING'), unit('PENDING', 'READY'), unit('REWORK', 'WAITING')] })).toBe(2)
  })
})
