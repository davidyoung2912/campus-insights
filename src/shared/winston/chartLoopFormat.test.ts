import { describe, expect, it } from 'vitest'
import { daysText, loopLabel, ratioText } from './chartLoopFormat'

describe('chart loop wording', () => {
  it('never shows a missing ratio as zero', () => {
    expect(ratioText(null)).toBe('not enough yet')
    expect(ratioText(0)).toBe('0%')
    expect(ratioText(0.456)).toBe('46%')
  })
  it('words days', () => {
    expect(daysText(undefined)).toBe('not enough yet')
    expect(daysText(1)).toBe('1 day')
    expect(daysText(12.34)).toBe('12.3 days')
  })
  it('labels known codes and passes unknown ones through', () => {
    expect(loopLabel('NO_CHANGE')).toBe('No change')
    expect(loopLabel('X')).toBe('X')
  })
})
