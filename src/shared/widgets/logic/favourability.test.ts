import { describe, expect, it } from 'vitest'
import { changeDisplay, severityDisplay } from './favourability'
import { trustFor, trustForCertification, worstTrust } from './trust'

describe('changeDisplay', () => {
  it('keeps direction and judgement separate', () => {
    expect(changeDisplay('UP', 'UNFAVORABLE')).toEqual({ arrow: 'up', tone: 'bad', words: 'Up, unfavourable' })
    expect(changeDisplay('DOWN', 'FAVORABLE')).toEqual({ arrow: 'down', tone: 'good', words: 'Down, favourable' })
  })
  it('says nothing about good or bad when it does not apply', () => {
    expect(changeDisplay('FLAT', 'NOT_APPLICABLE')).toEqual({ arrow: 'flat', tone: 'neutral', words: 'Flat' })
    expect(changeDisplay(undefined, undefined).arrow).toBe('none')
    expect(changeDisplay('SIDEWAYS', 'MAYBE').words).toBe('Direction unknown')
  })
  it('shows a severity badge only when there is something to say', () => {
    expect(severityDisplay('NONE')).toBeNull()
    expect(severityDisplay('CRITICAL')?.tone).toBe('bad')
  })
})

describe('trust', () => {
  it('knows every data status and distrusts unknown ones', () => {
    expect(trustFor('CURRENT').tone).toBe('good')
    expect(trustFor('STALE').icon).toBe('warning')
    expect(trustFor('SOMETHING_NEW').label).toBe('Not certified')
  })
  it('maps certification to a status', () => {
    expect(trustForCertification('CERTIFIED').label).toBe('Current')
    expect(trustForCertification('PROVISIONAL').label).toBe('Not certified')
    expect(trustForCertification('ILLUSTRATIVE').tone).toBe('info')
  })
  it('shows the worst of a group', () => {
    expect(worstTrust(['CURRENT', 'STALE', 'ILLUSTRATIVE']).label).toBe('Stale')
    expect(worstTrust(['CURRENT', 'PARTIAL', 'STALE']).label).toBe('Partial')
    expect(worstTrust([]).label).toBe('Current')
  })
})
