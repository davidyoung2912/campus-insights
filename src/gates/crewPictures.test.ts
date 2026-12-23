import { describe, expect, it } from 'vitest'
import {
  CREW_FLOWS, fieldStepsPicture, jobCalendarPicture, jobPoints, leadBarsPicture, rateBarsPicture, rosterSplitPicture,
} from '../features/constituent/domain/crewMorePictures'
import type { CrewBatchesData, CrewCompanyData, CrewFieldData, CrewJobsData, CrewScorecardData } from '../shared/api/types'

// The VP6 mappings: each picture says only what the response said.

const job = (id: string, state: string, windowDate: string, fieldState = 'NOT_STARTED') => ({
  id, state, windowDate, fieldState, stateLabel: state, fieldLabel: fieldState, propertyName: id, categoryTitle: 'Paint', windowLabel: 'Morning', offeredUntil: '2026-12-24',
})

describe('crew pictures', () => {
  it('puts each job on its window day and speaks of offers first', () => {
    const d = { asOfDate: '2026-12-22', jobs: [job('A', 'ACCEPTED', '2026-12-22'), job('B', 'OFFERED', '2026-12-27')] } as unknown as CrewJobsData
    expect(jobCalendarPicture(d).marks.map((m) => [m.date, m.state])).toEqual([['2026-12-22', 'good'], ['2026-12-27', 'watch']])
    expect(jobPoints(d).map((p) => p.markId)).toEqual(['B', 'A'])
  })
  it('marks a blocked visit on the arrival step', () => {
    expect(fieldStepsPicture({ state: 'BLOCKED', stateLabel: 'Blocked' } as CrewFieldData).marks.map((m) => m.state)).toEqual(['bad', 'later', 'later'])
  })
  it('gives one bar for each lead and day, and none without a lead', () => {
    const b = (id: string, leadId: string | null) => ({ id, leadId, leadGivenName: leadId && 'Sam', leadIsYou: false, leadUnitsThatDay: 4, workDate: '2026-12-22' })
    const d = { leadDayCapacity: 6, batches: [b('1', 'w'), b('2', 'w'), b('3', null)] } as unknown as CrewBatchesData
    expect(leadBarsPicture(d).marks.map((m) => m.valueText)).toEqual(['4 of 6 units'])
  })
  it('draws rates only, and hatches one with no value', () => {
    const card = { measures: [
      { code: 'A', title: 'On time', unit: 'percent', value: null, status: 'UNAVAILABLE', numerator: 0, denominator: 0 },
      { code: 'B', title: 'Response', unit: 'hours', value: 3, status: 'AVAILABLE', numerator: 3, denominator: 1 },
    ] } as unknown as CrewScorecardData
    expect(rateBarsPicture(card).marks.map((m) => [m.id, m.hidden, m.valueText])).toEqual([['A', true, 'No data']])
  })
  it('groups the roster by state, one equal part each', () => {
    const c = { workers: [{ id: 'x', givenName: 'X', state: 'EXPIRED', stateLabel: 'Expired' }, { id: 'y', givenName: 'Y', state: 'ACTIVE', stateLabel: 'Active' }] } as unknown as CrewCompanyData
    expect(rosterSplitPicture(c).marks.map((m) => [m.id, m.value])).toEqual([['y', 1], ['x', 1]])
  })
  it('keeps the process paths free of figures', () => {
    expect(Object.keys(CREW_FLOWS)).toEqual(['detail', 'evidence', 'invoices'])
    for (const f of Object.values(CREW_FLOWS)) expect(f.data.marks.map((m) => m.label).join(' ')).not.toMatch(/\d/)
  })
})
