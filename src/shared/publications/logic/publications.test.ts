import { describe, expect, it } from 'vitest'
import { kindLabel, targetState } from './publications'

describe('publishing outward', () => {
  it('puts a late reply before anything else', () => {
    expect(targetState({ waitingSinceUtc: '2026-12-14T09:00:00Z', late: true, closedReason: 'This job is closed.' }).label).toBe('Reply late')
    expect(targetState({ waitingSinceUtc: '2026-12-14T09:00:00Z', late: false }).label).toBe('Reply waiting')
  })
  it('says when a record is closed', () => {
    expect(targetState({ late: false, closedReason: 'This job is closed.' }).label).toBe('Closed')
    expect(targetState({ late: false }).label).toBe('Open')
    expect(kindLabel('CONNECT_PACKAGE')).toBe('University package')
  })
})
