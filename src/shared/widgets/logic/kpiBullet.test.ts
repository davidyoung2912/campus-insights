import { describe, expect, it } from 'vitest'
import { kpiBullet } from './kpiBullet'

describe('kpi bullet', () => {
  it('puts value, target and prior on one zero-based scale and says it in words', () => {
    const b = kpiBullet({ value: 0.92, targetValue: 0.95, priorValue: 0.9, unit: 'PERCENT' })
    expect(b?.valueAt).toBeLessThan(b?.targetAt ?? 0)
    expect(b?.priorAt).toBeLessThan(b?.valueAt ?? 0)
    expect(b?.text).toBe('92.0% against a target of 95.0% (3.0% under target); last period 90.0%.')
  })
  it('is absent without a value or target, for a score, or for a negative', () => {
    expect(kpiBullet({ value: 1, unit: 'COUNT' })).toBeNull()
    expect(kpiBullet({ targetValue: 1, unit: 'COUNT' })).toBeNull()
    expect(kpiBullet({ value: 1, targetValue: 2, unit: 'SCORE' })).toBeNull()
    expect(kpiBullet({ value: -1, targetValue: 2, unit: 'COUNT' })).toBeNull()
    expect(kpiBullet({ value: 0, targetValue: 0, unit: 'COUNT' })).toBeNull()
  })
  it('leaves the prior out when it is not there and says on target when level', () => {
    const b = kpiBullet({ value: 5, targetValue: 5, unit: 'COUNT' })
    expect(b?.priorAt).toBeNull()
    expect(b?.text).toContain('on target')
  })
})
