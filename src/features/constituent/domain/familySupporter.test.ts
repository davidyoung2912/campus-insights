import { describe, expect, it } from 'vitest'
import { FAMILY_PERSONA_TABS } from './familyPersonas'
import { appointmentText, openTasks, SUPPORTER_LIVE_PAGES, supporterViewOf, taskStateText } from './familySupporter'
import { isLivePage } from './familyTasks'

describe('the family supporter pages (FAM7)', () => {
  it('draws data on every supporter page that is not an Access page', () => {
    expect(SUPPORTER_LIVE_PAGES).toHaveLength(9)
    for (const path of SUPPORTER_LIVE_PAGES) {
      const [app, tab, page] = path.split('/') as [string, string, string]
      expect(isLivePage(app, tab, page), path).toBe(true)
      expect(supporterViewOf(page), path).toBeDefined()
    }
    const supporterPages = FAMILY_PERSONA_TABS.flatMap((t) => t.pages).filter((p) => p.source.startsWith('FA01'))
    expect(supporterPages.filter((p) => p.phase === 'FAM7')).toHaveLength(9)
  })

  it('words a task, a list of open ones and an appointment', () => {
    expect(taskStateText({ state: 'DONE', dueDate: '2026-12-30' })).toBe('Done')
    expect(taskStateText({ state: 'OVERDUE', dueDate: '2026-12-30' })).toMatch(/^Overdue, was due /)
    expect(openTasks([{ state: 'DONE' }, { state: 'OPEN' }])).toEqual([{ state: 'OPEN' }])
    expect(appointmentText('2027-01-05', 545)).toMatch(/ at 09:05$/)
  })
})
