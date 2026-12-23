// Guard (docs/bundle-size-plan.md, BS3): each About site loads its pages on demand, so one visit downloads the words of the page it shows and not all of them.
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'

const SITES = ['ui/AboutSite', 'suite/ui/SuiteAboutSite', 'living/ui/LivingAboutSite', 'constituent/ui/ConstituentAboutSite'].map((s) => `src/features/about/${s}.tsx`)
/** What a site file may import straight away: the frame, the menu's words and the loader. */
const FRAME = /\/(SiteLayout|sitePagesOf|suiteIcons)$|\/domain\/|\/shared\/|^react/

describe('the About sites', () => {
  it('import no page module statically', () => {
    for (const file of SITES) {
      const found = [...readFileSync(file, 'utf8').matchAll(/^import (?!type )[^\n]*? from '([^']+)'/gm)].map((m) => m[1]!)
      expect(found.length, file).toBeGreaterThan(2)
      expect(found.filter((from) => !FRAME.test(from)), file).toEqual([])
    }
  })
})
