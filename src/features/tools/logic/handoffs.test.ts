import { describe, expect, it } from 'vitest'
import type { ToolResultData } from '../../../shared/api/types'
import { actionTitle, resultText, scenarioRequest, winstonQuestion, actionState } from './handoffs'

const data: ToolResultData = {
  code: 'whatif', hypothetical: true, currencyCode: 'USD',
  inputs: [{ key: 'paceShiftPoints', value: -5, fromPage: false }, { key: 'rentChangePercent', value: 0, fromPage: true }, { key: 'offlineBeds', value: 10, fromPage: false }],
  facts: [{ key: 'missing', label: 'Weeks left', unit: 'COUNT' }],
  comparison: { baseLabel: 'Baseline', scenarioLabel: 'What-if', lines: [{ key: 'beds', label: 'Leased beds', unit: 'COUNT', base: 100, scenario: 90, delta: -10 }] },
  working: ['Baseline less the shift.'], basis: 'Leasing pace baseline.',
}

describe('tool handoffs', () => {
  it('copies the scope, the figures and the working, and says a missing value is missing', () => {
    const text = resultText('Quick what-if', 'Harborstone · Fall 2027', data, '1 Dec 2026')
    expect(text.split('\n')[0]).toBe('Quick what-if (Harborstone · Fall 2027)')
    expect(text).toContain('Hypothetical')
    expect(text).toContain('Weeks left: Not available')
    expect(text).toContain('Leased beds: What-if 90, Baseline 100 (−10)')
    expect(text).toContain('- Baseline less the shift.')
    expect(text).toContain('As of 1 Dec 2026.')
  })
  it('saves the inputs the figures were worked out from, over the same scope', () => {
    expect(scenarioRequest(' Slow ', { filters: { propertyId: 'p', academicYearId: 'y', termType: 'FALL' } }, data))
      .toEqual({ name: 'Slow', paceShiftPoints: -5, rentChangePercent: 0, offlineBeds: 10, propertyId: 'p', termType: 'FALL' })
    expect(scenarioRequest('  ', {}, data)).toBeNull()
    expect(scenarioRequest('x', {}, { ...data, inputs: [] })).toBeNull()
  })
  it('keeps an action title within the form’s limit', () => {
    expect(actionTitle('Beds to target', 'x'.repeat(300))).toHaveLength(200)
  })
  it('has a question only where Winston has something to answer', () => {
    expect(winstonQuestion('dscr')).toBe('Why is NOI off budget?')
    expect(winstonQuestion('capital')).toBeNull()
  })
})

describe('actionState', () => {
  it('links a selected exception, else carries the draft into the details', () => {
    expect(actionState('Tool', { line: 'All', subject: { type: 'exception', id: 'e', label: 'x' } }, {})).toEqual({ draftException: { exceptionId: 'e', propertyId: undefined, title: 'Follow up: Tool (All)' } })
    expect(actionState('Tool', { line: 'All' }, { draft: 'd'.repeat(3000) })).toMatchObject({ draftDetails: 'd'.repeat(2000) })
    expect(actionState('Tool', { line: 'All' }, {})).toEqual({ draftAction: 'Follow up: Tool (All)' })
  })
})
