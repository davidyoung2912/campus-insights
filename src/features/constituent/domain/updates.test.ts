import { describe, expect, it } from 'vitest'
import type { FamilyTaskData, HouseholdWorkspace, ProspectData } from '../../../shared/api/types'
import { familyUpdates, householdUpdates, MAX_UPDATES, prospectUpdates } from './updates'

const task = (over: Partial<FamilyTaskData>): FamilyTaskData => ({ id: 'a', code: 'CONTACT_CONFIRM', title: 'Sign the guaranty', explanation: '', dueDate: '2026-12-30', state: 'OPEN', ...over })

describe('constituent updates', () => {
  it('says where a task has got to in plain words', () => {
    expect(familyUpdates([task({})])[0]!.status).toMatch(/^To do by /)
    expect(familyUpdates([task({ state: 'OVERDUE' })])[0]!.status).toMatch(/^Past due since /)
    expect(familyUpdates([task({ completedAtUtc: '2026-12-01T10:00:00Z' })])[0]!.status).toMatch(/^Done on /)
  })
  it('keeps the list short', () => expect(familyUpdates(Array.from({ length: 20 }, (_, i) => task({ id: String(i) })))).toHaveLength(MAX_UPDATES))
  it('lists only a household member’s own open tasks', () => {
    const row = { assigneeNo: null, assignee: null, due: null, private: false, notes: [] }
    const w = { tasks: [{ ...row, id: '1', title: 'Bins', mine: true, done: false }, { ...row, id: '2', title: 'Theirs', mine: false, done: false }, { ...row, id: '3', title: 'Old', mine: true, done: true }] } as unknown as HouseholdWorkspace
    expect(householdUpdates(w).map((u) => u.title)).toEqual(['Bins'])
  })
  it('has nothing for a prospect who has not applied', () => expect(prospectUpdates({ handoff: null } as unknown as ProspectData)).toEqual([]))
})
