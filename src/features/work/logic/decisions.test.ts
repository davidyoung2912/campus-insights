import { describe, expect, it } from 'vitest'
import { moved } from '../../../shared/data/moved'
import { optionLines, statusBadge } from './decisions'

describe('decision requests', () => {
  it('reads one option per line', () => expect(optionLines(' Keep \n\nChange\n')).toEqual(['Keep', 'Change']))
  it('marks a late request before its status', () => expect(statusBadge('OPEN', true)).toBe('badge--warn'))
  it('moves a topic and leaves the ends alone', () => {
    expect(moved(['a', 'b', 'c'], 2, -1)).toEqual(['a', 'c', 'b'])
    expect(moved(['a', 'b'], 0, -1)).toEqual(['a', 'b'])
  })
})
