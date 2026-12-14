import { describe, expect, it } from 'vitest'
import type { MycroftFindingDetail } from '../../../shared/api/types'
import { COMMENT_MAX, actionDraftTitle, canAcknowledge, evidenceNote, reasonText, readingText, recoveredAt, standing, textProblem } from './findingModel'

const detail = (state: string, cls = 'OWNER', acknowledged = false) => ({
  finding: { state }, you: { audienceClass: cls, acknowledged, canAssign: true },
  history: [{ toState: 'RECOVERED', occurredAtUtc: '2026-12-14T10:00:00Z' }, { toState: 'ACTIVE', occurredAtUtc: '2026-12-14T08:00:00Z' }],
}) as unknown as MycroftFindingDetail

describe('finding words', () => {
  it('words the history reasons and shows an unknown one plainly', () => {
    expect(reasonText('BREACH_DETECTED')).toBe('Mycroft found the condition')
    expect(reasonText('SOMETHING_NEW')).toBe('Something new')
  })
  it('shows a reading with its unit and a missing one as a dash, never zero', () => {
    expect(readingText(5, 'DAYS')).toBe('5 days')
    expect(readingText(92.456, 'PERCENT')).toBe('92.46 %')
    expect(readingText(3, 'COUNT')).toBe('3')
    expect(readingText(null, 'DAYS')).toBe('-')
    expect(readingText(0, 'DAYS')).toBe('0 days')
  })
  it('notes stale or partial data and a stated limit, and nothing for clean evidence', () => {
    expect(evidenceNote({ freshness: 'CURRENT', completeness: 'COMPLETE', limitation: null })).toBe('')
    expect(evidenceNote({ freshness: 'STALE', completeness: 'QUALIFIED', limitation: 'Feed is late' })).toBe('Data stale. qualified data. Feed is late')
  })
  it('says who has the finding', () => {
    expect(standing(detail('ACTIVE'))).toBe('You own this finding.')
    expect(standing(detail('ACTIVE', 'INFORM', true))).toBe('You are being kept informed. You have acknowledged it.')
  })
})

describe('what can be done', () => {
  it('offers Acknowledge only while it is live and not yet done', () => {
    expect(canAcknowledge(detail('ACTIVE'))).toBe(true)
    expect(canAcknowledge(detail('ACTIVE', 'OWNER', true))).toBe(false)
    expect(canAcknowledge(detail('RECOVERED'))).toBe(false)
    expect(canAcknowledge(detail('BASELINED'))).toBe(false)
  })
  it('finds when it recovered', () => {
    expect(recoveredAt(detail('RECOVERED'))).toBe('2026-12-14T10:00:00Z')
    expect(recoveredAt(detail('ACTIVE'))).toBeNull()
  })
  it('keeps an action draft title short', () => {
    expect(actionDraftTitle('A work order is late')).toBe('Follow up: A work order is late')
    expect(actionDraftTitle('x'.repeat(400)).length).toBe(200)
  })
  it('checks comment text', () => {
    expect(textProblem('  ', true)).not.toBeNull()
    expect(textProblem('  ', false)).toBeNull()
    expect(textProblem('x'.repeat(COMMENT_MAX), true)).toBeNull()
    expect(textProblem('x'.repeat(COMMENT_MAX + 1), true)).not.toBeNull()
  })
})
