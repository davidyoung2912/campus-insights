import { describe, expect, it } from 'vitest'
import type { CommsSendResult, CommsTemplateData } from '../../../shared/api/types'
import { answerText, audienceLabel, needsCode, phaseLabel, rateText, resultText, sendIssue, statusLabel, templateOptions } from './commsModel'

const tpl = (code: string, kind: string, takesDate = false): CommsTemplateData => ({ code, kind, category: 'SERVICE', title: code.toLowerCase(), phases: ['DAILY'], takesDate, body: 'Body.' })
const templates = [tpl('ACK_X', 'ACKNOWLEDGEMENT'), tpl('NOTICE_X', 'NOTICE', true), tpl('REQ_X', 'REQUEST')]
const form = { templateCode: 'NOTICE_X', propertyId: 'p1', audienceKind: 'PROPERTY', audienceCode: '', onDate: '' }

describe('resident communications words', () => {
  it('says a missing rate is not zero', () => {
    expect(rateText(null)).toBe('None issued yet')
    expect(rateText(0)).toBe('0.0%')
    expect(rateText(16.7)).toBe('16.7%')
    expect(answerText(undefined)).toBe('No answers yet')
    expect(answerText(2)).toBe('2.0 days')
  })

  it('names audiences and phases', () => {
    expect(audienceLabel('PROPERTY')).toBe('The whole property')
    expect(audienceLabel('UNIT', 'U-101')).toBe('One unit: U-101')
    expect(audienceLabel('PHASE', 'MOVE_OUT')).toBe('A lease phase: Moving out')
    expect(phaseLabel(undefined)).toBe('All phases')
    expect(needsCode('PROPERTY')).toBe(false)
    expect(needsCode('UNIT')).toBe(true)
    expect(statusLabel('PENDING')).toBe('Waiting for a second person')
  })

  it('lists notices first, then requests, then acknowledgements', () => {
    expect(templateOptions(templates).map((o) => o.value)).toEqual(['NOTICE_X', 'REQ_X', 'ACK_X'])
  })

  it('finds the first thing missing from a send', () => {
    expect(sendIssue({ ...form, templateCode: '' }, templates)).toBe('Choose what to send.')
    expect(sendIssue({ ...form, propertyId: '' }, templates)).toBe('Choose a property.')
    expect(sendIssue({ ...form, audienceKind: 'UNIT' }, templates)).toBe('Say which account, unit or building.')
    expect(sendIssue({ ...form, audienceKind: 'PHASE' }, templates)).toBe('Choose a lease phase.')
    expect(sendIssue({ ...form, templateCode: 'REQ_X', onDate: '2026-12-20' }, templates)).toBe('This template does not take a day.')
    expect(sendIssue({ ...form, onDate: '2026-12-20' }, templates)).toBeNull()
    expect(sendIssue(form, templates)).toBeNull()
  })

  it('says what a send did', () => {
    const r = (status: string, extra: Partial<CommsSendResult> = {}): CommsSendResult => ({ status, audience: 4, notInPhase: 0, needsApproval: false, approvalThreshold: 3, sent: 0, ...extra }) as CommsSendResult
    expect(resultText(r('WOULD_SEND', { audience: 1 }))).toBe('This would go to 1 resident at once.')
    expect(resultText(r('WOULD_WAIT', { notInPhase: 2 }))).toContain('more than 3, so a second person must approve it first. 2 residents in a lease phase this does not apply to are left out.')
    expect(resultText(r('SENT', { sent: 2 }))).toBe('Sent to 2 residents.')
    expect(resultText(r('PENDING'))).toContain('Not sent yet')
    expect(resultText(r('APPROVED', { sent: 4 }))).toBe('Approved. Sent to 4 residents.')
    expect(resultText(r('REJECTED'))).toBe('Rejected. Nothing was sent.')
  })
})
