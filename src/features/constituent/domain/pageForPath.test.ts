import { describe, expect, it } from 'vitest'
import { APPS, pageForPath, pagesFor, tabRoute, tabsFor } from './apps'

describe('pageForPath', () => {
  it('finds every page a profile can open, each under its own key', () => {
    for (const app of Object.values(APPS)) {
      for (const profile of app.profiles) {
        const keys = tabsFor(app, profile).flatMap((tab) => pagesFor(profile, tab).map((p) => {
          const found = pageForPath(app, profile, tabRoute(app, tab, p.key))
          expect(found?.key).toBe(`${tab.key}/${p.key}`)
          return found!.key
        }))
        expect(new Set(keys).size).toBe(keys.length)
      }
    }
  })

  it('knows nothing about other addresses', () => {
    expect(pageForPath(APPS.family, APPS.family.profiles[0]!, '/family/nowhere')).toBeNull()
  })
})
