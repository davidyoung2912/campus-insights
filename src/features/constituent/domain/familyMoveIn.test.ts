import { describe, expect, it } from 'vitest'
import { checklistSummary, emptyArrivalText, logSummary, MOVE_IN_LIVE_PAGES, noticeSummary } from './familyMoveIn'
import { isLivePage } from './familyTasks'

describe('family move-in words', () => {
  it('summarises the checklist', () => {
    expect(checklistSummary([])).toBe('There is no checklist for you.')
    expect(checklistSummary([{ status: 'DONE' }, { status: 'OPEN' }, { status: 'OPEN' }, { status: 'OPEN' }])).toBe('1 of 4 done.')
    expect(checklistSummary([{ status: 'DONE' }])).toBe('Every item is done.')
  })

  it('counts notices and emergencies', () => {
    expect(noticeSummary([])).toBe('There are no notices for this property right now.')
    expect(noticeSummary([{ kind: 'SERVICE' }])).toBe('1 notice.')
    expect(noticeSummary([{ kind: 'EMERGENCY' }, { kind: 'SERVICE' }])).toBe('2 notices, 1 of them an emergency.')
  })

  it('says why the arrival page is empty', () => {
    expect(emptyArrivalText({ showArrival: false, arrival: [] })).toMatch(/not part of your relationship/)
    expect(emptyArrivalText({ showArrival: true, arrival: [] })).toMatch(/not posted/)
    expect(emptyArrivalText({ showArrival: true, arrival: [{} as never] })).toBe('')
  })

  it('summarises the would-be-sent log', () => {
    expect(logSummary([])).toBe('Nothing would be sent right now.')
    expect(logSummary([{ sent: true }, { sent: false }, { sent: true }])).toBe('Would be sent: 2. Held back by your choices: 1.')
  })

  it('lists live pages that the page switch draws', () => {
    for (const id of MOVE_IN_LIVE_PAGES) {
      const [app, tab, page] = id.split('/') as [string, string, string]
      expect(isLivePage(app, tab, page)).toBe(true)
    }
  })
})
