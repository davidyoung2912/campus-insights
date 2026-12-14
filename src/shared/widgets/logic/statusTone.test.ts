import { describe, expect, it } from 'vitest'
import { statusTone } from './statusTone'

describe('status emphasis', () => {
  it.each([
    ['Late', 'bad'], ['Overdue by 3 days', 'bad'], ['CRITICAL', 'bad'], ['Blocked', 'bad'],
    ['High', 'warn'], ['At risk', 'warn'], ['Pending', 'warn'],
    ['Completed', 'good'], ['On track', 'good'], ['Resolved', 'good'],
    ['Open', 'neutral'], ['In progress', 'neutral'], ['Not started', 'neutral'], ['No issues', 'neutral'], ['', 'neutral'],
  ])('%s is %s', (text, tone) => expect(statusTone(text)).toBe(tone))
})
