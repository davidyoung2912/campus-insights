import { describe, expect, it } from 'vitest'
import { TAPE_LIMIT, addToTape, describeChange, evaluate, type TapeLine } from './calculator'

const value = (text: string, v = {}) => { const r = evaluate(text, v); return r.ok ? r.value : r.error }

describe('evaluate', () => {
  it('follows the usual order, with brackets and unary minus', () => {
    expect(value('2 + 3 * 4')).toBe(14)
    expect(value('(2 + 3) × 4')).toBe(20)
    expect(value('-3 − -5')).toBe(2)
    expect(value('10 ÷ 4')).toBe(2.5)
    expect(value('0.1 + 0.2')).toBe(0.3)
    expect(value('1,250 * 2')).toBe(2500)
  })
  it('reads percentages as a desk calculator does', () => {
    expect(value('15% of 200')).toBe(30)
    expect(value('200 + 10%')).toBe(220)
    expect(value('200 - 25%')).toBe(150)
    expect(value('200 * 10%')).toBe(20)
    expect(value('50%')).toBe(0.5)
  })
  it('uses the last result and the memory', () => {
    expect(value('ans * 2', { ans: 4 })).toBe(8)
    expect(value('m + 1', { memory: 9 })).toBe(10)
    expect(value('ans')).toMatch(/no last result/)
  })
  it('says what is wrong instead of guessing', () => {
    expect(value('1 / 0')).toMatch(/divide by zero/)
    expect(value('(1 + 2')).toMatch(/bracket/)
    expect(value('2 +')).toMatch(/not complete/)
    expect(value('2 3')).toMatch(/left over/)
    expect(value('alert(1)')).toMatch(/not something/)
    expect(value('')).toMatch(/Type a sum/)
    expect(value('1+'.repeat(150))).toMatch(/too long/)
  })
})

describe('describeChange', () => {
  it('gives the difference and the percent change', () => {
    expect(describeChange('200', '230', false).lines).toEqual(['+30 (230 less 200).', '+15% change (the difference divided by 200).'])
  })
  it('separates points from percent', () => {
    expect(describeChange('90%', '92', true).lines).toEqual(['+2 percentage points (92% less 90%).', '+2.22% relative change (the difference divided by 90%).'])
  })
  it('has no percent change from zero', () => {
    expect(describeChange('0', '5', false).lines?.[1]).toMatch(/not available/)
    expect(describeChange('', '5', false).ok).toBe(false)
  })
})

describe('tape', () => {
  it('keeps the newest first, with a limit', () => {
    let tape: TapeLine[] = []
    for (let i = 0; i < TAPE_LIMIT + 5; i++) tape = addToTape(tape, `${i}`, i)
    expect(tape).toHaveLength(TAPE_LIMIT)
    expect(tape[0]).toMatchObject({ value: TAPE_LIMIT + 4, id: TAPE_LIMIT + 5 })
  })
})
