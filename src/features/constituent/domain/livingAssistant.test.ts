import { describe, expect, it } from 'vitest'
import type { DeviceStore } from '../../../shared/data/deviceStorage'
import type { AssistantDuty } from '../../../shared/api/types'
import { canComplete, discardDraft, dutyState, inspectionBody, readDraft, saveDraft, unanswered } from './livingAssistant'

const memory = (): DeviceStore => {
  const m = new Map<string, string>()
  return { getItem: (k) => m.get(k) ?? null, setItem: (k, v) => void m.set(k, v), removeItem: (k) => void m.delete(k) }
}
const items = [{ code: 'A' }, { code: 'B' }, { code: 'C' }]
const duty = (over: Partial<AssistantDuty>) => ({ state: 'Open', blocked: null, overdue: false, evidenceRequired: false, steps: [{ done: true }], ...over }) as AssistantDuty

describe('community assistant drafts and duties', () => {
  it('keeps a draft per person and drops anything that is not an answer', () => {
    const store = memory()
    expect(saveDraft('u1', { area: 'LOBBY', listVersion: 1, answers: { A: 'pass' } }, store)).toBe(true)
    expect(readDraft('u2', store)).toBeNull()
    store.setItem('campus-living.inspection-draft.u1', JSON.stringify({ area: 'LOBBY', listVersion: 1, answers: { A: 'pass', B: 'maybe' }, note: 'x' }))
    expect(readDraft('u1', store)).toEqual({ area: 'LOBBY', listVersion: 1, answers: { A: 'pass' } })
    discardDraft('u1', store)
    expect(readDraft('u1', store)).toBeNull()
  })

  it('says when the device will not keep a draft', () => {
    expect(saveDraft('u1', { area: 'LOBBY', listVersion: 1, answers: {} }, null)).toBe(false)
  })

  it('splits answers into passed and failed', () => {
    const draft = { area: 'LOBBY', listVersion: 1, answers: { A: 'pass', C: 'fail' } } as const
    expect(unanswered(items, draft.answers)).toBe(1)
    expect(inspectionBody(items, draft)).toEqual({ area: 'LOBBY', listVersion: 1, passed: ['A'], failed: ['C'] })
  })

  it('completes a duty only when steps, training and evidence allow', () => {
    expect(canComplete(duty({}), '')).toBe(true)
    expect(canComplete(duty({ evidenceRequired: true }), '')).toBe(false)
    expect(canComplete(duty({ blocked: 'Needs a course' }), '')).toBe(false)
    expect(dutyState(duty({ overdue: true }))).toBe('Overdue')
    expect(dutyState(duty({}))).toBe('1 of 1 steps done')
  })
})
