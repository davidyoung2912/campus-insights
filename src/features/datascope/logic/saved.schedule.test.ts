import { describe, expect, it } from 'vitest'
import { scheduleBlocker } from './saved'

describe('what can be scheduled', () => {
  it('is a saved table, not a story or a method view', () => {
    expect(scheduleBlocker({ kind: 'STORY', address: null })).toMatch(/story/)
    expect(scheduleBlocker({ kind: 'ANALYSIS', address: 'd=WORK&m=ORDERS&x=COMPARE' })).toMatch(/method/)
    expect(scheduleBlocker({ kind: 'ANALYSIS', address: 'd=WORK&m=ORDERS' })).toBe('')
  })
})
