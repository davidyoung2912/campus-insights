import { describe, expect, it } from 'vitest'
import { MAX_COMMANDS, isCommandShortcut, matchCommands } from './commandBar'

const key = { key: 'k', ctrlKey: false, metaKey: false, altKey: false, shiftKey: false }

describe('command bar', () => {
  it('opens on Ctrl+K or Command+K only', () => {
    expect(isCommandShortcut({ ...key, ctrlKey: true })).toBe(true)
    expect(isCommandShortcut({ ...key, key: 'K', metaKey: true })).toBe(true)
    expect(isCommandShortcut(key)).toBe(false)
    expect(isCommandShortcut({ ...key, ctrlKey: true, shiftKey: true })).toBe(false)
  })
  it('offers only pages the person may open', () => {
    expect(matchCommands('risk', [])).toEqual([])
    expect(matchCommands('risk', ['RISK.READ']).map((t) => t.to)).toEqual(['/reviews/risk'])
  })
  it('matches every word, puts a leading match first and stops at the limit', () => {
    const all = ['FINANCE.READ', 'OPERATIONS.READ', 'PORTFOLIO.READ', 'LEASING.READ', 'ACTIONS.WRITE', 'REPORTS.EXPORT']
    expect(matchCommands('my actions', all).map((t) => t.code)).toEqual(['my-actions'])
    expect(matchCommands('re', all)[0]!.label.toLowerCase().startsWith('re')).toBe(true)
    expect(matchCommands('', all)).toHaveLength(MAX_COMMANDS)
  })
})
