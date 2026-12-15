import { describe, expect, it } from 'vitest'
import type { BoardPostData, PackingItemData } from '../../../shared/api/types'
import { amountProblem, filterPosts, groupByDate, groupPacking, labelsOf, longestDigitRun, membersText, netLine, parseAmount, postProblem, spotsText, toggleDiet, transferLine } from './communityLife'

const post = (category: string): BoardPostData => ({ id: category, category, categoryLabel: category, title: 't', body: 'b', posted: '2026-12-01', state: 'PUBLISHED', stateLabel: '', mine: false, reported: false, canResolve: false, canReport: true, canDemoApprove: false })

describe('community life words', () => {
  it('says how many places are left', () => {
    expect(spotsText(null)).toBe('No limit on places')
    expect(spotsText(undefined)).toBe('No limit on places')
    expect(spotsText(0)).toBe('No places left')
    expect(spotsText(1)).toBe('1 place left')
    expect(spotsText(12)).toBe('12 places left')
  })

  it('groups items by day in the order given', () => {
    const g = groupByDate([{ date: 'a', n: 1 }, { date: 'a', n: 2 }, { date: 'b', n: 3 }, { date: 'a', n: 4 }])
    expect(g.map((x) => [x.date, x.items.length])).toEqual([['a', 2], ['b', 1], ['a', 1]])
  })

  it('never holds more dietary needs than the limit and can remove one', () => {
    expect(toggleDiet(['VEGAN'], 'HALAL')).toEqual(['VEGAN', 'HALAL'])
    expect(toggleDiet(['VEGAN', 'HALAL'], 'VEGAN')).toEqual(['HALAL'])
    expect(toggleDiet(['A', 'B', 'C', 'D'], 'E')).toEqual(['A', 'B', 'C', 'D'])
  })

  it('turns codes into labels and drops unknown ones', () => {
    expect(labelsOf(['VEGAN', 'X', 'HALAL'], [{ code: 'HALAL', label: 'Halal' }, { code: 'VEGAN', label: 'Vegan' }])).toEqual(['Vegan', 'Halal'])
  })

  it('counts members', () => {
    expect(membersText(1)).toBe('1 member')
    expect(membersText(9)).toBe('9 members')
  })
})

describe('board posts', () => {
  it('mirrors the server: length, plain words, no address and no phone number', () => {
    expect(postProblem('Blue scarf', 'Left in the laundry room.')).toBeNull()
    expect(postProblem('Hi', 'Left in the laundry room.')?.field).toBe('title')
    expect(postProblem('Blue scarf', 'Hmm')?.field).toBe('body')
    expect(postProblem('Blue scarf', 'x'.repeat(201))?.field).toBe('body')
    expect(postProblem('Blue scarf', 'Write me at a@b.com please')?.field).toBe('body')
    expect(postProblem('Blue scarf', 'See www.example.org for a photo')?.field).toBe('body')
    expect(postProblem('Call', 'Ring 555 123 4567 after six')?.field).toBe('body')
    expect(postProblem('Room', 'Meet at 6 on floor 3 near room 12')).toBeNull()
  })

  it('counts a phone number as one run of digits', () => {
    expect(longestDigitRun('555 123 4567')).toBe(10)
    expect(longestDigitRun('(555) 123-4567')).toBe(10)
    expect(longestDigitRun('at 6 on floor 3')).toBe(1)
  })

  it('puts lost and found together and filters by the rest', () => {
    const all = [post('LOST'), post('FOUND'), post('SWAP'), post('ASK'), post('FREE')]
    expect(filterPosts(all, 'ALL')).toHaveLength(5)
    expect(filterPosts(all, 'LOSTFOUND').map((p) => p.category)).toEqual(['LOST', 'FOUND'])
    expect(filterPosts(all, 'SWAP').map((p) => p.category)).toEqual(['SWAP'])
  })
})

describe('packing list and bills', () => {
  it('groups the packing list in first-seen order', () => {
    const item = (code: string, group: string): PackingItemData => ({ code, label: code, group, claimedBy: null, mine: false })
    expect(groupPacking([item('A', 'Kitchen'), item('B', 'Cleaning'), item('C', 'Kitchen')]).map((g) => [g.group, g.items.length])).toEqual([['Kitchen', 2], ['Cleaning', 1]])
  })

  it('reads a typed amount as dollars and cents', () => {
    expect(parseAmount('42.5')).toBe(42.5)
    expect(parseAmount('$60')).toBe(60)
    expect(parseAmount('0')).toBeNull()
    expect(parseAmount('1.234')).toBeNull()
    expect(parseAmount('-5')).toBeNull()
    expect(parseAmount('abc')).toBeNull()
    expect(amountProblem('', 2000)).toMatch(/Enter the amount/)
    expect(amountProblem('2500', 2000)).toMatch(/2,000/)
    expect(amountProblem('42.50', 2000)).toBeNull()
  })

  it('says who is owed and who owes, from the server figures', () => {
    expect(netLine({ name: 'Ines', isMe: false, net: 40 })).toBe('Ines is owed $40.00.')
    expect(netLine({ name: 'You', isMe: true, net: -20 })).toBe('You owe $20.00.')
    expect(netLine({ name: 'You', isMe: true, net: 20 })).toBe('You are owed $20.00.')
    expect(netLine({ name: 'Roommate 3', isMe: false, net: 0 })).toBe('Roommate 3 is all square.')
  })

  it('writes a payment in the first or third person', () => {
    expect(transferLine({ from: 'You', to: 'Ines', amount: 20, fromMe: true, toMe: false })).toBe('You pay Ines $20.00')
    expect(transferLine({ from: 'Ines', to: 'You', amount: 5.5, fromMe: false, toMe: true })).toBe('Ines pays you $5.50')
    expect(transferLine({ from: 'Roommate 3', to: 'Ines', amount: 20, fromMe: false, toMe: false })).toBe('Roommate 3 pays Ines $20.00')
  })
})
