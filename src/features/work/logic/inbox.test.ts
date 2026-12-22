import { describe, expect, it } from 'vitest'
import type { InboxRow } from '../../../shared/api/types'
import { inAppRoute, laneFrom, rowActions, snoozeUntil, unreadIds } from './inbox'

const row = (sourceCode: string, actions: string[], notificationIds: string[] = []): InboxRow =>
  ({ lane: 'NEEDS_ME', sourceCode, subjectType: 'ACTION', title: 't', sinceUtc: '2026-12-14T09:00:00Z', waitingCount: 0, reason: 'r', route: '/work', actions, notificationIds })

describe('inbox rules', () => {
  it('reads a return and an acknowledgement by where the row came from', () => {
    expect(rowActions(row('HANDOFF_FOR_ME', ['APPROVE', 'RETURN'])).map((a) => a.key)).toEqual(['acceptHandoff', 'returnHandoff'])
    expect(rowActions(row('MY_EXCEPTION', ['ACKNOWLEDGE', 'RETURN'])).map((a) => a.key)).toEqual(['acknowledge', 'returnException'])
    expect(rowActions(row('FINDING_FOR_ME', ['ACKNOWLEDGE'])).map((a) => a.key)).toEqual(['acknowledgeFinding'])
  })
  it('uses the hand-off calls for work passed to a duty', () => {
    expect(rowActions(row('DUTY_FOR_ME', ['ACKNOWLEDGE', 'RETURN'])).map((a) => a.key)).toEqual(['acceptDuty', 'returnDuty'])
    expect(rowActions(row('DUTY_FOR_ME', ['DONE', 'RETURN'])).map((a) => a.key)).toEqual(['finishDuty', 'returnDuty'])
  })
  it('drops an action it does not know', () => expect(rowActions(row('MY_ACTION', ['NEW_THING']))).toEqual([]))
  it('follows only addresses inside the app', () => {
    expect(inAppRoute('/work/actions/1')).toBe('/work/actions/1')
    expect(inAppRoute('//elsewhere.example')).toBeNull()
    expect(inAppRoute('https://elsewhere.example')).toBeNull()
  })
  it('falls back to the first lane, caps a bulk read and counts a snooze from now', () => {
    expect(laneFrom('nope')).toBe('me')
    expect(unreadIds([row('NOTICE:X', ['MARK_READ'], Array.from({ length: 150 }, (_, i) => String(i)))])).toHaveLength(100)
    expect(snoozeUntil('3', Date.UTC(2026, 11, 14, 9))).toBe('2026-12-17T09:00:00.000Z')
  })
})
