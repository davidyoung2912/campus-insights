import { describe, expect, it } from 'vitest'
import { APPS, findProfile } from './apps'
import { CONTACT_PAGE_KEYS, clockTime, DELEGATE_LIVE_PAGES, delegateViewOf, minuteOf } from './familyDelegate'
import { isLivePage } from './familyTasks'

describe('the move-in delegate pages (FAM8)', () => {
  it('draws data on every delegate page that is not an Access page', () => {
    expect(DELEGATE_LIVE_PAGES).toHaveLength(10)
    for (const path of DELEGATE_LIVE_PAGES) {
      const [app, tab, page] = path.split('/') as [string, string, string]
      expect(isLivePage(app, tab, page), path).toBe(true)
      expect(delegateViewOf(page), path).toBeDefined()
    }
  })

  it('gives the emergency contact the verification and notice pages only', () => {
    expect(CONTACT_PAGE_KEYS).toHaveLength(2)
    expect(findProfile(APPS.family, 'emergency')!.pageAccess?.contacts).toEqual(CONTACT_PAGE_KEYS)
  })

  it('reads and words a time', () => {
    expect(minuteOf('09:05')).toBe(545)
    expect(clockTime(545)).toBe('09:05')
    expect(minuteOf('25:00')).toBeNull()
  })
})
