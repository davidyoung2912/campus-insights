import { describe, expect, it } from 'vitest'
import { EXCEPTION_TYPES, actionViewFrom, applyActionView, isGuid, isValidDueDate, moveLabel, nextActionStatuses, nextExceptionStatuses, words } from './workRules'
import type { ActionItem } from '../../../shared/api/types'

const a = (o: Partial<ActionItem>): ActionItem => ({ actionId: 'x', title: 't', priorityCode: 'MEDIUM', statusCode: 'OPEN', createdAtUtc: '2026-01-01T00:00:00Z', ...o })

describe('moves', () => {
  it('offers what the server allows', () => {
    expect(nextActionStatuses('BLOCKED')).toEqual(['OPEN', 'IN_PROGRESS', 'CANCELLED'])
    expect(nextActionStatuses('COMPLETED')).toEqual(['OPEN'])
    expect(nextExceptionStatuses('RESOLVED')).toEqual(['OPEN'])
    expect(nextActionStatuses('UNKNOWN')).toEqual([])
  })
  it('words a reopen only for closed work', () => {
    expect(moveLabel('COMPLETED', 'OPEN')).toBe('Reopen')
    expect(moveLabel('IN_PROGRESS', 'OPEN')).toBe('Move back to open')
    expect(moveLabel('OPEN', 'COMPLETED')).toBe('Complete')
  })
})

describe('action views', () => {
  const items = [
    a({ actionId: '1', priorityCode: 'LOW', dueDate: '2026-03-01' }),
    a({ actionId: '2', priorityCode: 'HIGH', dueDate: '2026-04-01' }),
    a({ actionId: '3', priorityCode: 'LOW', isOverdue: true, dueDate: '2026-01-01' }),
    a({ actionId: '4', statusCode: 'BLOCKED' }),
    a({ actionId: '5', statusCode: 'COMPLETED', completedAtUtc: '2026-02-01T00:00:00Z' }),
    a({ actionId: '6', statusCode: 'COMPLETED', completedAtUtc: '2026-02-05T00:00:00Z' }),
    a({ actionId: '7', statusCode: 'CANCELLED' }),
  ]
  const ids = (v: Parameters<typeof applyActionView>[0]) => applyActionView(v, items).map((i) => i.actionId)
  it('hides closed work from the open views and puts overdue, then priority, first', () => {
    expect(ids('property')).toEqual(['3', '2', '4', '1'])
  })
  it('filters overdue, blocked and completed', () => {
    expect(ids('overdue')).toEqual(['3'])
    expect(ids('blocked')).toEqual(['4'])
    expect(ids('done')).toEqual(['6', '5'])
  })
  it('falls back to the first view', () => {
    expect(actionViewFrom('nope').key).toBe('mine')
    expect(actionViewFrom('overdue').key).toBe('overdue')
  })
})

describe('due date', () => {
  it('accepts empty and future real dates only', () => {
    expect(isValidDueDate('', '2026-12-06')).toBe(true)
    expect(isValidDueDate('2026-12-06', '2026-12-06')).toBe(true)
    expect(isValidDueDate('2026-12-05', '2026-12-06')).toBe(false)
    expect(isValidDueDate('2027-02-30', '2026-12-06')).toBe(false)
    expect(isValidDueDate('12/12/2027', '2026-12-06')).toBe(false)
  })
})

describe('exception types', () => {
  it('lists the kinds the API accepts, each readable as words', () => {
    expect(EXCEPTION_TYPES).toContain('OTHER')
    expect(new Set(EXCEPTION_TYPES).size).toBe(EXCEPTION_TYPES.length)
    expect(words('UTILITY_ANOMALY')).toBe('Utility anomaly')
  })
})

describe('record ids', () => {
  it('accepts only a GUID', () => {
    expect(isGuid('3f2504e0-4f89-11d3-9a0c-0305e82c3301')).toBe(true)
    expect(isGuid('42')).toBe(false)
    expect(isGuid(undefined)).toBe(false)
  })
})
