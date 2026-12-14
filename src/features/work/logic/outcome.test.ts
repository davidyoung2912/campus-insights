import { describe, expect, it } from 'vitest'
import { canGiveFeedback, FEEDBACK_REASONS, gapWords, reasonWord, verdictTone, verdictWord, watchLine } from './outcome'

describe('outcome words', () => {
  it('words a gap with its direction', () => {
    expect(gapWords(-3)).toBe('3.0 points behind last year')
    expect(gapWords(0.44)).toBe('0.4 points ahead of last year')
    expect(gapWords(0)).toBe('level with last year')
  })
  it('keeps the verdict apart from praise or blame', () => {
    expect(verdictTone('RECOVERED')).toBe('good')
    expect(verdictTone('WORSE')).toBe('bad')
    expect(verdictTone('UNKNOWN')).toBe('neutral')
    expect(verdictTone(null)).toBe('neutral')
    expect(verdictWord(null)).toBe('Waiting for the observation date')
    expect(verdictWord('NO_CHANGE')).toBe('No change')
  })
  it('asks for feedback only once a verdict exists and only once', () => {
    expect(canGiveFeedback({ verdictCode: null, feedbackReasonCode: null })).toBe(false)
    expect(canGiveFeedback({ verdictCode: 'WORSE', feedbackReasonCode: null })).toBe(true)
    expect(canGiveFeedback({ verdictCode: 'WORSE', feedbackReasonCode: 'HELPFUL' })).toBe(false)
  })
  it('offers the same reason codes the server accepts', () => {
    expect(FEEDBACK_REASONS.map((r) => r.code)).toEqual(['HELPFUL', 'ALREADY_KNEW', 'NOT_RELEVANT', 'WRONG_STEP', 'TOO_VAGUE', 'OTHER'])
    expect(reasonWord('TOO_VAGUE')).toBe('Too vague to act on')
    expect(reasonWord(undefined)).toBe('')
  })
  it('says what the baseline was while waiting and the verdict text afterwards', () => {
    const base = { baselineValue: -3, baselineDate: '2026-12-14', observeOnDate: '2026-12-28', verdictCode: null, verdictText: null }
    expect(watchLine(base)).toContain('3.0 points behind last year')
    expect(watchLine(base)).toContain('2026-12-28')
    expect(watchLine({ ...base, verdictCode: 'IMPROVING', verdictText: 'The gap narrowed.' })).toBe('The gap narrowed.')
  })
})
