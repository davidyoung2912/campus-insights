import { describe, expect, it } from 'vitest'
import type { HouseholdTask } from '../../../shared/api/types'
import { boardSummary, orderTasks, taskOwner } from './livingHousehold'

const task = (title: string, over: Partial<HouseholdTask> = {}): HouseholdTask =>
  ({ id: title, title, assigneeNo: null, assignee: null, due: null, done: false, private: false, mine: true, notes: [], ...over })

describe('roommate board', () => {
  it('lists open tasks first, by due date, undated last', () => {
    const rows = [task('c'), task('done', { done: true, due: '2026-01-01' }), task('b', { due: '2026-02-02' }), task('a', { due: '2026-02-01' })]
    expect(orderTasks(rows).map((t) => t.title)).toEqual(['a', 'b', 'c', 'done'])
  })
  it('says who a task belongs to and how many are open', () => {
    expect(taskOwner(task('x', { private: true, assignee: 'Ines' }))).toBe('Only you')
    expect(taskOwner(task('x'))).toBe('Anyone')
    expect(boardSummary([task('x')])).toBe('1 task is open.')
    expect(boardSummary([])).toBe('Nothing is open.')
  })
})
