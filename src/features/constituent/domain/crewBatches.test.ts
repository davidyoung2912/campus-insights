import { describe, expect, it } from 'vitest'
import type { CrewBatchCandidateData, CrewBatchData, CrewBatchUnitData } from '../../../shared/api/types'
import { batchSummary, batchTone, canJoinPhase, candidateProperties, dayOptions, doneNotYet, floorGroups, leadText, planProblems, planServerErrors, progressText, readinessTone, reworkQueue, todaysBatches } from './crewBatches'

const cand = (turnId: string, propertyId: string, building: string, floor: number, stage: string): CrewBatchCandidateData =>
  ({ turnId, propertyId, propertyName: propertyId === 'p1' ? 'Alder' : 'Birch', buildingCode: building, floorNumber: floor, unitCode: turnId, turnStage: stage, turnStageLabel: stage, moveInDate: '2027-01-10' })
const unit = (turnId: string, state: CrewBatchUnitData['state']): CrewBatchUnitData => ({ turnId, state } as CrewBatchUnitData)
const batch = (id: string, workDate: string, units: CrewBatchUnitData[]): CrewBatchData => ({ id, workDate, units } as CrewBatchData)

describe('crew batch words', () => {
  it('tones each state', () => {
    expect((['COMPLETE', 'REWORK', 'LATE', 'TODAY', 'PLANNED'] as const).map(batchTone)).toEqual(['good', 'bad', 'bad', 'warn', 'neutral'])
    expect((['READY', 'WAITING', 'PAST'] as const).map(readinessTone)).toEqual(['good', 'warn', 'neutral'])
  })
  it('says progress and the lead in plain words', () => {
    expect(progressText({ doneCount: 1, unitCount: 3, progressPercent: 33 })).toBe('1 of 3 done (33%)')
    expect(leadText({ leadGivenName: 'Sam', leadIsYou: false, leadUnitsThatDay: 3 }, 8)).toBe('Lead: Sam, 3 of 8 units that day')
    expect(leadText({ leadGivenName: 'Sam', leadIsYou: true, leadUnitsThatDay: 3 }, 8)).toBe('Lead: you, 3 of 8 units that day')
    expect(leadText({ leadGivenName: null, leadIsYou: false, leadUnitsThatDay: 0 }, 8)).toBe('Crew lead not shown')
  })
  it('summarises for each role', () => {
    const base = { batchCount: 3, todayCount: 1, reworkUnitCount: 0 }
    expect(batchSummary({ ...base, roleCode: 'ADMIN' })).toBe('3 batches, 1 today.')
    expect(batchSummary({ ...base, roleCode: 'ADMIN', batchCount: 1, reworkUnitCount: 2 })).toBe('1 batch, 1 today, 2 units sent back.')
    expect(batchSummary({ ...base, roleCode: 'TECHNICIAN', batchCount: 0 })).toBe('You do not lead a batch right now.')
    expect(batchSummary({ ...base, roleCode: 'DISPATCHER', batchCount: 0 })).toBe('No crew batches are planned.')
    expect(batchSummary({ ...base, roleCode: 'INVOICE_SUBMITTER' })).toBe('Your role does not work the crew batches.')
  })
  it('finds today and the rework queue', () => {
    const bs = [batch('a', '2026-12-14', [unit('1', 'DONE'), unit('2', 'REWORK')]), batch('b', '2026-12-15', [unit('3', 'REWORK')])]
    expect(todaysBatches(bs, '2026-12-14').map((b) => b.id)).toEqual(['a'])
    expect(reworkQueue(bs).map((x) => x.batch.id + ':' + x.unit.turnId)).toEqual(['a:2', 'b:3'])
    expect(doneNotYet(bs[1]!, '2026-12-14')).toBe(true)
    expect(doneNotYet(bs[0]!, '2026-12-14')).toBe(false)
  })
})

describe('the plan form', () => {
  it('lists a unit only when its stage is the phase or an earlier one', () => {
    expect(canJoinPhase('PAINT', 'PAINT')).toBe(true)
    expect(canJoinPhase('PAINT', 'INSPECT')).toBe(true)
    expect(canJoinPhase('PAINT', 'CLEAN')).toBe(false)
    expect(canJoinPhase('SIGN_OFF', 'INSPECT')).toBe(false)
    expect(canJoinPhase('INSPECT', 'INSPECT')).toBe(false)
  })
  it('groups candidates by building and floor for one property and phase, biggest first', () => {
    const cs = [cand('u1', 'p1', 'A', 2, 'PAINT'), cand('u2', 'p1', 'A', 2, 'REPAIR'), cand('u3', 'p1', 'B', 1, 'PAINT'), cand('u4', 'p1', 'A', 2, 'CLEAN'), cand('u5', 'p2', 'A', 2, 'PAINT')]
    const g = floorGroups(cs, 'p1', 'PAINT')
    expect(g.map((x) => [x.label, x.units.map((u) => u.turnId)])).toEqual([['Building A, floor 2', ['u1', 'u2']], ['Building B, floor 1', ['u3']]])
    expect(candidateProperties(cs)).toEqual([{ id: 'p1', name: 'Alder' }, { id: 'p2', name: 'Birch' }])
  })
  it('offers one day at a time from today for the horizon', () => {
    const d = dayOptions('2026-12-30', 3)
    expect(d.map((x) => x.value)).toEqual(['2026-12-30', '2026-12-31', '2027-01-01', '2027-01-02'])
    expect(d[0]!.label.startsWith('Today, ')).toBe(true)
    expect(dayOptions('nonsense', 3)).toEqual([])
  })
  it('checks the form and reads the server messages', () => {
    const ok = { propertyId: 'p', phaseCode: 'PAINT', workDate: '2026-12-15', leadId: 'l', turnIds: ['a'] }
    expect(planProblems(ok, 12)).toEqual({})
    expect(planProblems({ ...ok, turnIds: [] }, 12).turnIds).toBe('Choose at least one unit.')
    expect(planProblems({ ...ok, turnIds: ['a', 'b', 'c'] }, 2).turnIds).toBe('A batch holds at most 2 units.')
    expect(planProblems({ ...ok, leadId: '' }, 12).leadId).toBe('Choose the crew lead.')
    expect(planServerErrors({ workDate: ['Too late.'], other: ['x'] })).toEqual({ workDate: 'Too late.' })
    expect(planServerErrors(undefined)).toEqual({})
  })
})
