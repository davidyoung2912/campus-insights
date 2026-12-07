import { describe, expect, it } from 'vitest'
import { evidenceProblems, gateStatusText, signedPercent, slipText } from './comparisonModel'

describe('comparison model', () => {
  it('words gate status', () => {
    expect(gateStatusText('PENDING')).toBe('waiting for a decision')
    expect(gateStatusText('NOT_REQUESTED')).toBe('not requested')
    expect(gateStatusText('ODD')).toBe('odd')
  })
  it('formats a signed percentage', () => {
    expect(signedPercent(0.125)).toBe('+12.5%')
    expect(signedPercent(-0.05)).toBe('-5%')
    expect(signedPercent(0)).toBe('0%')
    expect(signedPercent(null)).toBe('–')
  })
  it('words schedule slip', () => {
    expect(slipText(14)).toBe('14 days late')
    expect(slipText(1)).toBe('1 day late')
    expect(slipText(-3)).toBe('3 days early')
    expect(slipText(0)).toBe('on baseline')
    expect(slipText(null)).toBe('–')
  })
  it('refuses a link as evidence', () => {
    expect(evidenceProblems({ title: 'Design', reference: 'DOC-1' })).toEqual({})
    expect(evidenceProblems({ title: '', reference: '' })).toHaveProperty('title')
    expect(evidenceProblems({ title: 't', reference: 'https://x.example' })).toHaveProperty('reference')
    expect(evidenceProblems({ title: 't', reference: 'C:\\a\\b' })).toHaveProperty('reference')
  })
})
