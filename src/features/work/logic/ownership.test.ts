import { describe, expect, it } from 'vitest'
import { ownerHistoryText, reasonOk } from './ownership'

describe('exception ownership', () => {
  it('asks for a reason that says something', () => {
    expect(reasonOk('  no ')).toBe(false)
    expect(reasonOk('Not my site')).toBe(true)
    expect(reasonOk('x'.repeat(301))).toBe(false)
  })
  it('tells how an exception got to someone', () => {
    const at = '2026-12-01T09:00:00Z'
    expect(ownerHistoryText({ ownerName: 'A', sourceCode: 'ROUTED', assignedAtUtc: at })).toBe('2026-12-01: Routed to A')
    expect(ownerHistoryText({ ownerName: 'A', sourceCode: 'ROUTED', endCode: 'NOT_MINE', reason: 'Wrong site', assignedAtUtc: at })).toBe('2026-12-01: Routed to A, who said it was not theirs: Wrong site')
  })
})
