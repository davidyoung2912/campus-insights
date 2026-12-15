import { describe, expect, it } from 'vitest'
import { COMMENT_MAX, canSeeRoom, noteProblem, trailText, waitingText } from './connectRoom'

describe('connectRoom', () => {
  it('asks for a note and limits it', () => {
    expect(noteProblem('  ')).toMatch(/short note/)
    expect(noteProblem('a'.repeat(COMMENT_MAX + 1))).toMatch(/characters/)
    expect(noteProblem('Please confirm the snapshot date.')).toBeNull()
  })
  it('refuses addresses and links', () => {
    expect(noteProblem('write to me@example.org')).toMatch(/links/)
    expect(noteProblem('see https://example.org')).toMatch(/links/)
    expect(noteProblem('see www.example.org')).toMatch(/links/)
  })
  it('opens the room only when in force and viewable', () => {
    const e = [{ productCode: 'EVIDENCE_ROOM', actionCodes: ['VIEW'] }]
    expect(canSeeRoom({ inForce: true, entitlements: e } as never)).toBe(true)
    expect(canSeeRoom({ inForce: false, entitlements: e } as never)).toBe(false)
    expect(canSeeRoom({ inForce: true, entitlements: [] } as never)).toBe(false)
  })
  it('says counts plainly', () => {
    expect(waitingText(0)).toMatch(/No comments/)
    expect(waitingText(1)).toBe('1 comment is waiting for a reply.')
    expect(waitingText(3)).toBe('3 comments are waiting for a reply.')
    expect(trailText(1, 1, 30)).toBe('In the last 30 days the room was opened 1 time and 1 comment was added.')
    expect(trailText(2, 0, 30)).toBe('In the last 30 days the room was opened 2 times and 0 comments were added.')
  })
})
