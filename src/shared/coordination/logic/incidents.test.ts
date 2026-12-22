import { describe, expect, it } from 'vitest'
import { incidentState, lines, noticeState, severityTone } from './incidents'

describe('incident words', () => {
  it('names states and tones', () => {
    expect(incidentState('STOOD_DOWN')).toContain('review')
    expect(severityTone('CRITICAL')).toBe('bad')
    expect(noticeState('PENDING')).toBe('Waiting for approval')
  })
  it('splits follow-ups by line', () => {
    expect(lines(' Fix the drain \n\n Call the insurer')).toEqual(['Fix the drain', 'Call the insurer'])
  })
})
