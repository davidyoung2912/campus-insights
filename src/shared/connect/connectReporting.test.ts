import { describe, expect, it } from 'vitest'
import { canSeePackages, canSeeScorecard, measureText, nextStep, packageTone, refreshText } from './connectReporting'

const ent = (productCode: string, actionCodes: string[] = ['VIEW']) => ({ productCode, productTitle: productCode, actionCodes, actionTitles: [] })

describe('connect reporting words', () => {
  it('shows beds as whole numbers and the ratio as a whole percent', () => {
    expect(measureText({ unit: 'BEDS', value: 1234, hiddenReason: null }, 5)).toBe('1,234')
    expect(measureText({ unit: 'RATIO', value: 0.9188, hiddenReason: null }, 5)).toBe('92%')
  })
  it('says why a value is hidden and never shows it as zero', () => {
    expect(measureText({ unit: 'BEDS', value: null, hiddenReason: 'SUPPRESSED' }, 5)).toMatch(/fewer than 5/)
    expect(measureText({ unit: 'RATIO', value: null, hiddenReason: 'NO_DATA' }, 5)).toBe('No snapshot yet')
    expect(measureText({ unit: 'BEDS', value: 0, hiddenReason: null }, 5)).toBe('0')
  })
  it('opens the scorecard or packages only when in force and viewable', () => {
    expect(canSeeScorecard({ inForce: true, entitlements: [ent('SCORECARD')] })).toBe(true)
    expect(canSeeScorecard({ inForce: false, entitlements: [ent('SCORECARD')] })).toBe(false)
    expect(canSeeScorecard({ inForce: true, entitlements: [ent('SCORECARD', ['COMMENT'])] })).toBe(false)
    expect(canSeePackages({ inForce: true, entitlements: [ent('SCORECARD')] })).toBe(false)
    expect(canSeePackages({ inForce: true, entitlements: [ent('REPORT_PACKAGE')] })).toBe(true)
  })
  it('names the snapshot date, or says there is none', () => {
    expect(refreshText('2026-12-01', (d) => d)).toBe('From the operating snapshot of 2026-12-01.')
    expect(refreshText(null, (d) => d)).toMatch(/no operating snapshot/)
  })
  it('chooses a tone from the status', () => {
    expect(packageTone('APPROVED')).toBe('good')
    expect(packageTone('REJECTED')).toBe('bad')
    expect(packageTone('DRAFT')).toBe('watch')
    expect(packageTone('PENDING_APPROVAL')).toBe('watch')
  })
  it('offers submit to the author, a decision only to someone else with the permission', () => {
    expect(nextStep({ status: 'DRAFT', canSubmit: true, createdByYou: true }, false)).toBe('SUBMIT')
    expect(nextStep({ status: 'REJECTED', canSubmit: true, createdByYou: false }, true)).toBe('SUBMIT')
    expect(nextStep({ status: 'PENDING_APPROVAL', canSubmit: false, createdByYou: false }, true)).toBe('DECIDE')
    expect(nextStep({ status: 'PENDING_APPROVAL', canSubmit: false, createdByYou: true }, true)).toBe('WAIT_FOR_OTHER')
    expect(nextStep({ status: 'PENDING_APPROVAL', canSubmit: false, createdByYou: false }, false)).toBe('NONE')
    expect(nextStep({ status: 'APPROVED', canSubmit: false, createdByYou: false }, true)).toBe('NONE')
  })
})
