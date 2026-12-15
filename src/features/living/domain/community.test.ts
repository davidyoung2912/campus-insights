import { describe, expect, it } from 'vitest'
import { agreementLine, choreLine, introProblem, INTERESTS_MAX, notSharedLine, toggleInterest } from './community'

describe('household words', () => {
  it('mirrors the server on an intro: short, plain words, no address', () => {
    expect(introProblem('Second-year, loves cooking')).toBeNull()
    expect(introProblem('x'.repeat(121))).toMatch(/120/)
    expect(introProblem('write me a@b.c')).toMatch(/plain words/)
    expect(introProblem('see www.example.org')).toMatch(/plain words/)
    expect(introProblem('  ')).toBeNull()
  })

  it('never holds more interests than the limit and lets one be taken off', () => {
    let list: string[] = []
    for (const c of ['A', 'B', 'C', 'D', 'E']) list = toggleInterest(list, c)
    expect(list).toHaveLength(INTERESTS_MAX)
    expect(list).not.toContain('E')
    expect(toggleInterest(list, 'B')).toEqual(['A', 'C', 'D'])
  })

  it('says where the agreement stands from the server people list', () => {
    const people = [{ name: 'You', isMe: true, confirmed: true }, { name: 'Roommate 3', isMe: false, confirmed: false }, { name: 'Noor', isMe: false, confirmed: false }]
    expect(agreementLine({ status: 'NONE', version: null, people })).toMatch(/not written/)
    expect(agreementLine({ status: 'WAITING', version: 2, people })).toBe('Version 2 is waiting for Roommate 3 and Noor.')
    expect(agreementLine({ status: 'IN_FORCE', version: 2, people })).toBe('Version 2 is agreed by everyone.')
  })

  it('says whose turn a chore is and whether it is done', () => {
    expect(choreLine('You', true, false)).toBe('Your turn this week.')
    expect(choreLine('Noor', false, false)).toBe("Noor's turn this week.")
    expect(choreLine('Noor', false, true)).toBe('Noor did this one.')
    expect(choreLine('You', true, true)).toBe('You did this one.')
  })

  it('counts roommates who have not shared without naming them', () => {
    expect(notSharedLine(0)).toBe('')
    expect(notSharedLine(1)).toBe('1 roommate has not shared yet.')
    expect(notSharedLine(2)).toBe('2 roommates have not shared yet.')
  })
})
