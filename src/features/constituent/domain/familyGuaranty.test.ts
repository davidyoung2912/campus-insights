import { describe, expect, it } from 'vitest'
import { isLivePage } from './familyTasks'
import { APPS } from './apps'
import { GUARANTY_LIVE_PAGES, guarantyViewOf, limitText } from './familyGuaranty'

describe('guarantor record pages', () => {
  it('are pages of the Documents tab and draw real data', () => {
    const tab = APPS.family.tabs.find((t) => t.key === 'documents')!
    for (const path of GUARANTY_LIVE_PAGES) {
      const key = path.split('/')[2]!
      expect(tab.pages.map((p) => p.key)).toContain(key)
      expect(isLivePage('family', 'documents', key)).toBe(true)
      expect(guarantyViewOf(key)).toBeDefined()
    }
  })

  it('says when there is no limit', () => {
    expect(limitText(null)).toBe('No stated limit')
    expect(limitText(11400)).toBe('$11,400')
  })
})
