import { describe, expect, it } from 'vitest'
import { SCENARIOS, actionErrorMessage, canRecover, canSimulate, certificationSummary, formatRows, isMetricCode, runSummary, statusView, thresholdText, triggerText } from './dataOpsModel'

describe('data operations model', () => {
  it('shows every dataset status in words with a tone', () => {
    expect(statusView('CURRENT')).toEqual({ label: 'Current', tone: 'good' })
    expect(statusView('STALE').tone).toBe('bad')
    expect(statusView('PARTIAL').tone).toBe('watch')
    expect(statusView('UNAVAILABLE').label).toBe('Unavailable')
    expect(statusView('SOMETHING_NEW')).toEqual({ label: 'SOMETHING_NEW', tone: 'neutral' })
    expect(statusView(undefined)).toEqual({ label: 'Not run', tone: 'neutral' })
  })

  it('offers a fault only on a current dataset and recovery only on another', () => {
    expect(canSimulate('CURRENT')).toBe(true)
    expect(canRecover('CURRENT')).toBe(false)
    for (const s of ['STALE', 'PARTIAL', 'UNAVAILABLE', 'UNCERTIFIED']) {
      expect(canSimulate(s)).toBe(false)
      expect(canRecover(s)).toBe(true)
    }
  })

  it('lists the three scenarios the server accepts', () => {
    expect(SCENARIOS.map((s) => s.value)).toEqual(['STALE', 'PARTIAL', 'FAILED'])
  })

  it('formats row counts and handles a missing one', () => {
    expect(formatRows(11000)).toBe('11,000')
    expect(formatRows(0)).toBe('0')
    expect(formatRows(null)).toBe('not recorded')
  })

  it('reads a metric code the way the server does', () => {
    expect(isMetricCode('OCC-004')).toBe(true)
    expect(isMetricCode(' fin-001 ')).toBe(true)
    expect(isMetricCode('OCC004')).toBe(false)
    expect(isMetricCode('OCC-04')).toBe(false)
    expect(isMetricCode('')).toBe(false)
  })

  it('explains a refused change in the server words when there are some', () => {
    expect(actionErrorMessage('conflict', 'This dataset is already STALE. Recover it first.')).toContain('Recover it first')
    expect(actionErrorMessage('conflict')).toContain('not in a state')
    expect(actionErrorMessage('forbidden')).toContain('role')
    expect(actionErrorMessage('server')).toBe('That did not work. Try again.')
  })

  it('summarises certification in the order of what matters', () => {
    expect(certificationSummary({ isCertified: true, implemented: false, registryAgrees: false })).toContain('documents only')
    expect(certificationSummary({ isCertified: true, implemented: true, registryAgrees: false })).toContain('differs')
    expect(certificationSummary({ isCertified: true, implemented: true, registryAgrees: true })).toContain('Certified')
    expect(certificationSummary({ isCertified: false, implemented: true, registryAgrees: true })).toContain('not certified')
  })
})

describe('exception rule wording', () => {
  it('words a threshold by its unit', () => {
    expect(thresholdText(90, 'PERCENT')).toBe('90%')
    expect(thresholdText(5, 'COUNT')).toBe('5')
    expect(thresholdText(0.15, 'RATIO')).toBe('0.15x')
    expect(thresholdText(2, 'STATUS_RANK')).toBe('partial or worse')
  })
  it('words the trigger and a run', () => {
    expect(triggerText('OCCUPANCY_BELOW')).toBe('below')
    expect(triggerText('PAST_DUE_ABOVE')).toBe('above')
    expect(triggerText('DATASET_STATUS_AT_LEAST')).toBe('at least')
    expect(runSummary({ rulesEvaluated: 3, raised: 2, alreadyRaised: 1 })).toBe('3 rules checked: 2 new exceptions raised, 1 already raised this month.')
  })
})
