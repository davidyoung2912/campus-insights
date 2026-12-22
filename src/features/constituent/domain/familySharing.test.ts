import { describe, expect, it } from 'vitest'
import { isLivePage } from './familyTasks'
import { accessEndsText, SHARING_LIVE_PAGES, sharingViewOf } from './familySharing'

describe('family sharing pages', () => {
  it('draws the five FAM6 pages with real data', () => {
    expect(SHARING_LIVE_PAGES).toHaveLength(5)
    for (const path of SHARING_LIVE_PAGES) {
      const [app, tab, page] = path.split('/') as [string, string, string]
      expect(isLivePage(app, tab, page)).toBe(true)
      expect(sharingViewOf(page)).toBeDefined()
    }
  })

  it('says how the access ends', () => {
    expect(accessEndsText({ lastDay: null, endsAtMoveIn: true })).toContain('move-in day')
    expect(accessEndsText({ lastDay: null, endsAtMoveIn: false })).toContain('until the resident stops it')
    expect(accessEndsText({ lastDay: '2027-02-01', endsAtMoveIn: false })).toContain('2027')
  })
})
