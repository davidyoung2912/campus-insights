import { describe, expect, it } from 'vitest'
import { draftProblems, endsLine, isOpen, latestDay, sharedLine, topicsFor } from './familyAccess'

const topics = [
  { code: 'MOVE_IN_STATUS', label: 'Move-in progress', explanation: '', roles: ['SUPPORTER', 'DELEGATE'] },
  { code: 'MOVE_IN_PICKUP', label: 'Key or item pickup', explanation: '', roles: ['DELEGATE'] },
]

describe('family access wording', () => {
  it('offers each role only its topics', () => expect(topicsFor(topics, 'SUPPORTER').map((t) => t.code)).toEqual(['MOVE_IN_STATUS']))

  it('says when nothing private is shared', () => {
    expect(sharedLine({ topics: [] }, topics)).toBe('Nothing private is shared.')
    expect(sharedLine({ topics: ['MOVE_IN_STATUS'] }, topics)).toBe('Shares move-in progress.')
  })

  it('says how an access ends', () => {
    expect(endsLine({ lastDay: null, endsAtMoveIn: true }, '2027-01-10')).toBe('Ends after move-in day, 10 January 2027.')
    expect(endsLine({ lastDay: '2027-02-01', endsAtMoveIn: false }, '2027-01-10')).toBe('Last day 1 February 2027.')
    expect(endsLine({ lastDay: null, endsAtMoveIn: false }, '2027-01-10')).toContain('until you stop it')
  })

  it('counts the latest day across a year end', () => expect(latestDay('2026-12-22', 30)).toBe('2027-01-21'))

  it('counts invitations and active access as open', () => {
    expect(isOpen({ status: 'PENDING' })).toBe(true)
    expect(isOpen({ status: 'EXPIRED' })).toBe(false)
  })

  it('asks for an address, a reason and an end', () => {
    expect(Object.keys(draftProblems({ email: 'x', purpose: 'no', lastDay: '', endsAtMoveIn: false }, true))).toEqual(['email', 'purpose', 'lastDay'])
    expect(draftProblems({ email: '', purpose: 'Help with the move', lastDay: '', endsAtMoveIn: true }, false)).toEqual({})
  })
})
