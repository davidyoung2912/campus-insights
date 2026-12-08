import { describe, expect, it } from 'vitest'
import type { ActionItem } from '../../../shared/api/types'
import { teamSummary } from './teamModel'

const action = (title: string, statusCode: string, dueDate?: string, completedAtUtc?: string) => ({ title, statusCode, dueDate, completedAtUtc }) as ActionItem

describe('team summary', () => {
  it('splits open, overdue and lately completed', () => {
    const s = teamSummary([action('b', 'OPEN', '2026-12-20'), action('a', 'OPEN', '2026-12-01'), action('done', 'COMPLETED', undefined, '2026-12-05T10:00:00Z'), action('old', 'COMPLETED', undefined, '2026-10-01T00:00:00Z')], '2026-12-07')
    expect(s.open.map((a) => a.title)).toEqual(['a', 'b'])
    expect(s.overdue.map((a) => a.title)).toEqual(['a'])
    expect(s.doneLately.map((a) => a.title)).toEqual(['done'])
  })
})
