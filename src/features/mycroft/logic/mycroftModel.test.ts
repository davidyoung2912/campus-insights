import { describe, expect, it } from 'vitest'
import type { MycroftAdminFinding, MycroftWorkerState } from '../../../shared/api/types'
import { agentView, changedText, durationText, eventTypeLabel, healthSentence, processingView, quarantineReason, shortLsn, sortWorkers, sourceStateView, workerView, findingSentence, findingStateView, outcomeText, ruleStateText, severityView, SEVERITIES, FINDING_SCOPES, ACTIVITY_KINDS, activityKindLabel, activityRoute, attentionItems, barHeights, findingTotals, propertyOptions, runStatusView, whoSentence } from './mycroftModel'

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

const finding = (state: string, audienceCount: number): MycroftAdminFinding => ({
  finding: { id: 'f', ruleCode: 'OPS-001', ruleName: 'Critical work order aging', title: 't', summary: 's', severity: 'HIGH', state, openedAtUtc: '2026-12-14T08:00:00Z', lastEvaluatedAtUtc: '2026-12-14T09:00:00Z', occurrenceCount: 1 },
  audienceCount,
  deliveredCount: audienceCount,
  acknowledgedCount: 0,
})

describe('findings and monitors (M3)', () => {
  it('says what a finding state and a severity mean, and shows an unknown code as it came', () => {
    expect(findingStateView('QUALIFIED').label).toContain('data not current')
    expect(findingStateView('BASELINED').label).toBe('There at go-live')
    expect(findingStateView('MONITORING_RECOVERY').tone).toBe('info')
    expect(findingStateView('ODD')).toEqual({ label: 'ODD', tone: 'neutral' })
    expect(severityView('CRITICAL')).toEqual({ label: 'Critical', tone: 'bad' })
    expect(severityView('MODERATE').tone).toBe('watch')
  })

  it('offers the severities worst first and the three views of findings', () => {
    expect(SEVERITIES.map((s) => s.value)).toEqual(['CRITICAL', 'HIGH', 'MODERATE', 'LOW', 'INFORMATIONAL'])
    expect(FINDING_SCOPES.map((s) => s.value)).toEqual(['open', 'recovered', 'all'])
  })

  it('names the last result of a monitor, and says so when it has not run', () => {
    expect(outcomeText('OPENED')).toBe('Opened a finding')
    expect(outcomeText('BASELINED')).toBe('Baseline taken')
    expect(outcomeText(null)).toBe('Not evaluated yet')
    expect(outcomeText('SOMETHING')).toBe('SOMETHING')
  })

  it('says whether a monitor is running or still on the plan', () => {
    expect(ruleStateText({ evaluating: true, buildPart: 'M3', stateCode: 'ACTIVE' })).toEqual({ text: 'Evaluating', tone: 'good' })
    expect(ruleStateText({ evaluating: false, buildPart: 'M6', stateCode: 'DRAFT' })).toEqual({ text: 'Planned for M6', tone: 'neutral' })
    expect(ruleStateText({ evaluating: false, buildPart: 'M3', stateCode: 'PAUSED' }).tone).toBe('watch')
  })

  it('summarises a list and warns about findings that reached nobody, but not baselined ones', () => {
    expect(findingSentence([])).toBe('No findings in this view.')
    expect(findingSentence([finding('ACTIVE', 2)])).toBe('1 finding.')
    expect(findingSentence([finding('ACTIVE', 0), finding('BASELINED', 0), finding('ACTIVE', 1)])).toContain('1 of them reached nobody')
  })
})

describe('Simulator and activity (M4)', () => {
  it('says who hears in the policy own words and never invents a recipient', () => {
    expect(whoSentence([{ roleLabel: 'Leasing manager', classCode: 'OWNER' }, { roleLabel: 'Regional manager', classCode: 'INFORM' }])).toBe('Leasing manager owns it; Regional manager is informed.')
    expect(whoSentence([])).toContain('Nobody')
  })

  it('lists properties with usable records first and marks the rest', () => {
    const options = propertyOptions([{ propertyCode: 'P-002', propertyName: 'Oak', available: 0 }, { propertyCode: 'P-003', propertyName: 'Elm', available: 4 }, { propertyCode: 'P-001', propertyName: 'Maple', available: 2 }], true)
    expect(options.map((o) => o.value)).toEqual(['P-001', 'P-003', 'P-002'])
    expect(options[0]!.label).toBe('P-001 Maple (2 usable)')
    expect(options.map((o) => o.disabled)).toEqual([false, false, true])
    expect(propertyOptions([{ propertyCode: 'P-002', propertyName: 'Oak', available: 1 }], false)[0]!.label).toBe('P-002 Oak')
  })

  it('counts open, urgent and recovered findings, and leaves baselined ones out of all three', () => {
    expect(findingTotals([
      { stateCode: 'ACTIVE', severityCode: 'CRITICAL', count: 2 },
      { stateCode: 'ACKNOWLEDGED', severityCode: 'LOW', count: 1 },
      { stateCode: 'RECOVERED', severityCode: 'HIGH', count: 4 },
      { stateCode: 'BASELINED', severityCode: 'HIGH', count: 9 },
    ])).toEqual({ open: 3, urgent: 2, recovered: 4, total: 16 })
  })

  it('scales bars to the busiest hour and never divides by zero', () => {
    expect(barHeights([0, 5, 10])).toEqual([0, 50, 100])
    expect(barHeights([1, 100])).toEqual([6, 100])
    expect(barHeights([0, 0, 0])).toEqual([0, 0, 0])
    expect(barHeights([])).toEqual([])
  })

  it('puts what needs attention first, worst first, and is silent when nothing does', () => {
    const quiet = { enabled: true, capture: { agentState: 'RUNNING' }, quarantined: 0, sourcesNeedingAttention: 0, workers: [{ stateCode: 'RUNNING' }] }
    expect(attentionItems(quiet, { failedDeliveries: 0, findings: [{ stateCode: 'RECOVERED', severityCode: 'HIGH', count: 1 }] })).toEqual([])
    expect(attentionItems(undefined, undefined)).toEqual([])
    const items = attentionItems({ ...quiet, capture: { agentState: 'PAUSED' }, quarantined: 2 }, { failedDeliveries: 1, findings: [{ stateCode: 'ACTIVE', severityCode: 'CRITICAL', count: 1 }] })
    expect(items.map((i) => i.tone)).toEqual(['bad', 'bad', 'watch', 'watch'])
    expect(items.at(-1)!.text).toBe('2 changes are set aside for review.')
    expect(items.find((i) => i.text.startsWith('1 bell item could'))).toBeDefined()
  })

  it('names the kinds, sends a row to the page that explains it, and shows run states in words', () => {
    expect(ACTIVITY_KINDS.map((k) => k.value)).toEqual(['CAPTURE', 'EVALUATION', 'FINDING', 'DELIVERY', 'SIMULATOR', 'ADMIN'])
    expect(activityKindLabel('FINDING')).toBe('Findings')
    expect(activityKindLabel('NEW_KIND')).toBe('NEW_KIND')
    expect(activityRoute({ kind: 'FINDING' })).toBe('/mycroft/findings')
    expect(activityRoute({ kind: 'SIMULATOR' })).toBe('/mycroft/simulator')
    expect(activityRoute({ kind: 'ADMIN' })).toBeNull()
    expect(runStatusView('REVERTED')).toEqual({ label: 'Recovered', tone: 'good' })
    expect(runStatusView('FAILED').label).toBe('Refused')
  })
})
