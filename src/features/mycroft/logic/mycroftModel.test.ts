import { describe, expect, it } from 'vitest'
import type { MycroftWorkerState } from '../../../shared/api/types'
import { agentView, changedText, durationText, eventTypeLabel, healthSentence, processingView, quarantineReason, shortLsn, sortWorkers, sourceStateView, workerView } from './mycroftModel'

const worker = (stageCode: string, stateCode: string): MycroftWorkerState => ({ workerCode: stageCode + '@x', stageCode, stateCode, lastTickAtUtc: '2026-12-14T12:00:00Z', ageSeconds: 3, tickCount: 9 })
const base = { enabled: true, capture: { agentState: 'RUNNING' }, sourcesNeedingAttention: 0, quarantined: 0, workers: [worker('Capture', 'RUNNING'), worker('CaptureAgent', 'RUNNING')] }

describe('mycroftModel', () => {
  it('describes the agent, workers, sources and processing in words, and shows an unknown code as it came', () => {
    expect(agentView('PAUSED')).toEqual({ label: 'Paused', tone: 'watch' })
    expect(agentView('NOT_INSTALLED').tone).toBe('bad')
    expect(agentView('ODD')).toEqual({ label: 'ODD', tone: 'neutral' })
    expect(workerView('STALE').label).toBe('Stopped')
    expect(sourceStateView('SCHEMA_DRIFT').tone).toBe('bad')
    expect(sourceStateView('HISTORY_INCOMPLETE').label).toBe('History incomplete')
    expect(processingView('PENDING').label).toBe('Waiting')
  })

  it('turns an event type into a sentence', () => {
    expect(eventTypeLabel('WorkOrder.Updated')).toBe('Work order updated')
    expect(eventTypeLabel('Capture.GapDetected')).toBe('Capture gap detected')
    expect(eventTypeLabel('LeasingPaceSnapshot.Inserted')).toBe('Leasing pace snapshot inserted')
    expect(eventTypeLabel('Plain')).toBe('Plain')
  })

  it('says how long something has waited', () => {
    expect(durationText(null)).toBe('none waiting')
    expect(durationText(0)).toBe('0 s')
    expect(durationText(12.4)).toBe('12 s')
    expect(durationText(184)).toBe('3 min 4 s')
    expect(durationText(7500)).toBe('2 h 5 min')
  })

  it('shortens a position but keeps a short one whole', () => {
    expect(shortLsn('0x00000000000000000A4D')).toBe('0x…0000A4D'.replace('0000A4D', '00000A4D'.slice(-8)))
    expect(shortLsn('0x12')).toBe('0x12')
    expect(changedText([])).toBe('')
    expect(changedText(['StatusCode', 'PriorityCode'])).toBe('StatusCode, PriorityCode')
  })

  it('knows a reason for every quarantine code it can be sent and shows others as they came', () => {
    for (const code of ['SCHEMA_DRIFT', 'MISSING_ENTITY_CODE', 'MISSING_SCOPE', 'ORPHAN_UPDATE_ROW', 'MALFORMED_ROW', 'CHECKPOINT_GAP']) expect(quarantineReason(code)).not.toBe(code)
    expect(quarantineReason('NEW_CODE')).toBe('NEW_CODE')
  })

  it('lists the workers that need a look first', () => {
    const sorted = sortWorkers([worker('Capture', 'RUNNING'), worker('Planner', 'STALE'), worker('Evaluator', 'FAILING')])
    expect(sorted.map((w) => w.stageCode)).toEqual(['Evaluator', 'Planner', 'Capture'])
  })

  it('answers whether Mycroft is healthy, worst news first', () => {
    expect(healthSentence(base).tone).toBe('good')
    expect(healthSentence({ ...base, enabled: false }).tone).toBe('neutral')
    expect(healthSentence({ ...base, capture: { agentState: 'NOT_INSTALLED' } }).text).toContain('mycroft-capture-sim.sql')
    expect(healthSentence({ ...base, workers: [] }).tone).toBe('watch')
    expect(healthSentence({ ...base, workers: [worker('Capture', 'FAILING')] })).toEqual({ text: '1 Mycroft worker is not running.', tone: 'bad' })
    expect(healthSentence({ ...base, capture: { agentState: 'PAUSED' } }).text).toContain('paused')
    expect(healthSentence({ ...base, sourcesNeedingAttention: 2 }).text).toBe('2 sources need attention.')
    expect(healthSentence({ ...base, quarantined: 1 }).text).toBe('1 change is set aside for review.')
  })
})
