import { describe, expect, it } from 'vitest'
import {
  CONNECT_FLOWS, obligationRingPicture, packageDotPictures, reviewRailPicture, scorecardPictures, submissionStepsPicture, summaryBedsPicture,
} from '../features/constituent/domain/connectPictures'
import { APPS } from '../features/constituent/domain/apps'
import type { ConnectAgreementData, ConnectObligationsData, ConnectPackagesData, ConnectScorecardData, ConnectPropertySummaryData } from '../shared/api/types'

// The VP10 mappings: each picture says only what the response said.

const hidden = { value: null, suppressed: true }
const measure = (value: number | null) => ({ code: 'LEASED_OCCUPANCY', name: 'Occupancy', unit: 'RATIO', value, hiddenReason: value === null ? 'SUPPRESSED' : null })

describe('campus connect pictures', () => {
  it('leaves a review or end date out when there is none', () => {
    const a = { id: 'a', state: 'REVIEW_OVERDUE', stateLabel: 'Review overdue', nextReviewDate: '2026-12-01', lastReviewedOn: null, endDate: null } as ConnectAgreementData
    expect(reviewRailPicture(a, '2026-12-23').marks).toMatchObject([{ id: 'next', state: 'bad', stateText: 'Review overdue' }])
  })
  it('hatches a suppressed bed count and never draws it as zero', () => {
    const s = { propertyName: 'P', smallNumberFloor: 5, buildings: [], leasedBeds: { value: 40, suppressed: false }, vacantBeds: hidden } as unknown as ConnectPropertySummaryData
    expect(summaryBedsPicture(s).marks[1]).toMatchObject({ hidden: true, value: null })
  })
  it('scales a ratio to a percent and keeps a hidden one hidden', () => {
    const s = { smallNumberFloor: 5, measures: [measure(0.92)] } as unknown as ConnectScorecardData
    expect(scorecardPictures(s)).toMatchObject([{ key: 'ratio', data: { limit: 100, marks: [{ value: 92, valueText: '92%' }] } }])
  })
  it('draws a measure across packs only where two packs show it', () => {
    const pack = (id: string, value: number | null) => ({ id, title: id, asOfDate: '2026-11-01', measures: [measure(value)] })
    const of = (...packages: unknown[]) => packageDotPictures({ smallNumberFloor: 5, packages } as unknown as ConnectPackagesData)
    expect(of(pack('a', 0.9), pack('b', null))).toEqual([])
    expect(of(pack('a', 0.9), pack('b', 0.8))[0]!.data.marks.map((m) => m.value)).toEqual([90, 80])
  })
  const obligations = {
    agreementId: 'a',
    obligations: [{ code: 'O1', name: 'One', isComplete: false, timing: 'DONE', timingLabel: 'Done', submissions: [{ id: 's', title: 'T', referenceCode: 'R', status: 'RETURNED', statusLabel: 'Sent back', submittedOn: '2026-12-01', reviewedOn: '2026-12-02', returnReason: 'Out of date' }] }],
  } as unknown as ConnectObligationsData
  it('fills the ring only for an obligation the server calls complete', () => {
    expect(obligationRingPicture(obligations).marks[0]).toMatchObject({ state: 'watch', stateText: 'Not complete yet' })
  })
  it('steps each submission to what Campus decided', () => {
    expect(submissionStepsPicture(obligations).marks.map((m) => [m.state, m.stateText])).toEqual([['done', 'Sent'], ['bad', 'Sent back']])
  })
  it('has a path for every Campus Connect page that is still a preview', () => {
    const pages = APPS.connect.tabs.filter((t) => t.key !== 'me').flatMap((t) => t.pages.map((p) => p.key))
    expect(Object.keys(CONNECT_FLOWS).sort()).toEqual([...pages].sort())
  })
})
