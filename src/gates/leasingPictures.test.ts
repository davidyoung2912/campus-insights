import { describe, expect, it } from 'vitest'
import { acceptedRingPicture, documentStepsPicture, feeSplitPicture, stageJourneyPicture, taskPoints, taskRingPicture, TRANSITION_FLOW } from '../features/constituent/domain/leasingApplicantPictures'
import { applyStepsPicture, searchBarsPicture } from '../features/constituent/domain/leasingPictures'
import { GUARANTOR_FLOW, handoverStepsPicture, inviteSpanPicture } from '../features/constituent/domain/leasingSupporterPictures'
import type { ApplicantWorkspace, ProspectData, PublicPropertySummary, SupporterHome } from '../shared/api/types'

// The VP7 mappings: each picture says only what the response said.

const version = (status: string, reviewedAtUtc: string | null) => ({ id: status, version: 1, status, statusLabel: status, submittedAtUtc: '2026-12-01T10:00:00Z', reviewedAtUtc })

describe('leasing pictures', () => {
  it('hatches a rent that is not published, never zero', () => {
    const p = [{ id: 'a', name: 'A', campusName: 'C', fromMonthlyRate: null }, { id: 'b', name: 'B', campusName: 'C', fromMonthlyRate: 700 }] as unknown as PublicPropertySummary[]
    expect(searchBarsPicture(p).marks.map((m) => [m.hidden, m.valueText])).toEqual([[true, 'Price on request'], [false, '$700.00']])
  })
  it('puts a withdrawn hand-off on the lease step', () => {
    const d = { saved: [], handoff: { status: 'WITHDRAWN', statusLabel: 'Withdrawn' } } as unknown as ProspectData
    expect(applyStepsPicture(d).marks.map((m) => m.state)).toEqual(['done', 'done', 'bad', 'later'])
  })
  it('takes the last stage observed as where it is now', () => {
    const e = (status: string, observedAtUtc: string) => ({ status, label: status, observedAtUtc, source: 's', sourceStatus: status })
    expect(stageJourneyPicture([e('B', '2026-12-10T00:00:00Z'), e('A', '2026-12-01T00:00:00Z')]).marks.map((m) => [m.label, m.state])).toEqual([['A', 'done'], ['B', 'current']])
  })
  it('leaves a step that is not needed out of the ring, and speaks of those to do', () => {
    const t = (code: string, status: string) => ({ code, title: code, status, dueDate: null })
    const tasks = [t('a', 'PENDING'), t('b', 'WAIVED')] as unknown as ApplicantWorkspace['tasks']
    expect(taskRingPicture(tasks).marks.map((m) => m.id)).toEqual(['a'])
    expect(taskPoints(tasks).map((p) => p.markId)).toEqual(['a'])
  })
  it('steps each version from sent to its outcome', () => {
    const docs = [{ requirementCode: 'ID', title: 'Proof', versions: [version('REPLACE_REQUESTED', '2026-12-02T00:00:00Z')] }] as unknown as ApplicantWorkspace['documents']
    expect(documentStepsPicture(docs).marks.map((m) => m.state)).toEqual(['done', 'done', 'bad'])
    expect(acceptedRingPicture(docs).marks[0]!.state).toBe('bad')
  })
  it('sizes each fee by the server’s amount and adds nothing up', () => {
    const fees = [{ code: 'A', title: 'Fee', amount: 50, currency: 'USD', state: 'PAID' }] as unknown as ApplicantWorkspace['fees']
    expect(feeSplitPicture(fees).marks.map((m) => [m.value, m.valueText, m.state])).toEqual([[50, '$50.00', 'done']])
  })
  it('shows how far a hand-off to Campus Family has got', () => {
    const s = [{ id: 's', sharedBy: 'Sam', family: { status: 'CONFIRMED_WAITING', statusLabel: 'Waiting' } }] as unknown as SupporterHome['shares']
    expect(handoverStepsPicture(s).marks.map((m) => m.state)).toEqual(['done', 'done', 'current'])
  })
  it('draws an end date only for an invitation that is still open', () => {
    expect(inviteSpanPicture({ status: 'EXPIRED', expiresAtUtc: '2026-12-01T00:00:00Z', kindLabel: 'Guarantor' }).marks).toEqual([])
  })
  it('keeps the process paths free of figures', () => {
    for (const f of [TRANSITION_FLOW, GUARANTOR_FLOW]) expect(f.marks.map((m) => m.label).join(' ')).not.toMatch(/\d/)
  })
})
