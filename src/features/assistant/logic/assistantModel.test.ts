import { describe, expect, it } from 'vitest'
import type { AiAnswerData } from '../../../shared/api/types'
import { MAX_QUESTION_CHARS, MAX_TRANSCRIPT, askErrorMessage, groundingLine, pushTurn, questionProblem, replaceTurn, safeRoute, segmentLabel, statusWarning, type Turn } from './assistantModel'

const answer = (over: Partial<AiAnswerData> = {}): AiAnswerData => ({
  answerId: 'a', answerText: 'x', answerClassification: 'FACT_SUMMARY', segments: [], sources: [], dataStatus: 'CURRENT', mode: 'OFFLINE', scopeLabel: 'Everything you can see', ...over,
})

describe('assistant model', () => {
  it('checks the question the way the server does', () => {
    expect(questionProblem('  ')).not.toBeNull()
    expect(questionProblem('What is occupancy?')).toBeNull()
    expect(questionProblem('x'.repeat(MAX_QUESTION_CHARS))).toBeNull()
    expect(questionProblem('x'.repeat(MAX_QUESTION_CHARS + 1))).not.toBeNull()
  })

  it('labels each kind of statement in words, not colour alone', () => {
    expect(segmentLabel('FACT_SUMMARY').label).toBe('Fact')
    expect(segmentLabel('INTERPRETATION').label).toBe('Interpretation')
    expect(segmentLabel('SUGGESTED_ACTION').label).toBe('Suggestion')
  })

  it('links only in-app routes', () => {
    expect(safeRoute('/performance')).toBe('/performance')
    expect(safeRoute('/work/exceptions')).toBe('/work/exceptions')
    expect(safeRoute('//elsewhere.example/')).toBeNull()
    expect(safeRoute('https://elsewhere.example/')).toBeNull()
    expect(safeRoute('javascript:alert(1)')).toBeNull()
    expect(safeRoute('/a?b=1')).toBeNull()
  })

  it('always states scope, date and status', () => {
    expect(groundingLine(answer({ asOfDate: '2026-12-07' }))).toBe('Everything you can see · as of 2026-12-07 · data status current')
    expect(groundingLine(answer())).toBe('Everything you can see · data status current')
  })

  it('warns unless the data is current', () => {
    expect(statusWarning('CURRENT')).toBeNull()
    for (const s of ['STALE', 'PARTIAL', 'UNAVAILABLE', 'ILLUSTRATIVE']) expect(statusWarning(s)).toEqual(expect.any(String))
  })

  it('keeps the latest turns and replaces one in place', () => {
    let turns: Turn[] = []
    for (let i = 0; i < MAX_TRANSCRIPT + 5; i++) turns = pushTurn(turns, { id: String(i), question: `q${i}` })
    expect(turns).toHaveLength(MAX_TRANSCRIPT)
    expect(turns[0]?.id).toBe('5')
    const next = replaceTurn(turns, '10', { error: 'no' })
    expect(next.find((t) => t.id === '10')?.error).toBe('no')
    expect(next.find((t) => t.id === '11')?.error).toBeUndefined()
  })

  it('says the dashboards still work when the budget is spent', () => {
    expect(askErrorMessage('rateLimited', 'You have used your assistant allowance for today.')).toContain('allowance')
    expect(askErrorMessage('rateLimited')).toContain('dashboards still work')
    expect(askErrorMessage('server')).toContain('dashboards still work')
    expect(askErrorMessage('forbidden')).toContain('role')
  })
})
