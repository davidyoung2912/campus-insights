// Guard: the Campus Living phase introductions describe only pages the server's navigation (LivingStageCatalog.cs) really has, and every phase has one.
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { LIVING_INTROS, livingIntroFor } from '../shared/living/livingIntros'
import { STAGE_LABELS } from '../features/living/domain/livingCopy'
import { COMPANION_POSES } from '../shared/ui/companionPoses'

const catalogue = readFileSync('server/CampusInsights.Api/Domain/LivingStageCatalog.cs', 'utf8')
const pages = [...catalogue.matchAll(/P\("([^"]+)", "([^"]+)", "([^"]+)", "([^"]+)"(?:, (true|false))?(?:, (true|false))?\)/g)].map((m) => ({
  stage: m[1]!, label: m[4]!, route: m[6] === 'true' ? `/living/${m[1]}/${m[2]}` : `/living/${m[1]}/${m[2]}/${m[3]}`,
}))
const STAGE_SLUG: Record<string, string> = { PRE_ARRIVAL: 'pre-arrival', MOVE_IN: 'move-in', DAILY: 'daily', COMMUNITY: 'community', RENEWAL: 'renewal', MOVE_OUT: 'move-out' }
const FRAME = { '/living/updates': 'Updates', '/living/me': 'Me' } as Record<string, string>

describe('Campus Living phase introductions', () => {
  it('has one for each lease phase, in the server order', () => {
    expect(LIVING_INTROS.map((i) => i.stageCode)).toEqual(Object.keys(STAGE_LABELS))
    expect(livingIntroFor('NOPE')).toBeUndefined()
  })
  it('is complete: intro, what is happening, goals, needs and features', () => {
    for (const i of LIVING_INTROS) {
      expect(i.subtext.length, i.stageCode).toBeGreaterThan(5)
      expect(i.intro.length, i.stageCode).toBeGreaterThanOrEqual(2)
      expect(i.happening.length, i.stageCode).toBeGreaterThanOrEqual(3)
      expect(i.goals.length, i.stageCode).toBeGreaterThanOrEqual(3)
      expect(i.needs.length, i.stageCode).toBeGreaterThanOrEqual(4)
      expect(i.features.length, i.stageCode).toBeGreaterThanOrEqual(4)
      expect(COMPANION_POSES, i.stageCode).toContain(i.pose)
    }
  })
  it('lists only pages that exist in that phase, with the page\'s own label', () => {
    for (const i of LIVING_INTROS) {
      const own = pages.filter((p) => p.stage === STAGE_SLUG[i.stageCode])
      expect(own.length, i.stageCode).toBeGreaterThan(0)
      for (const f of i.features) {
        if (f.route in FRAME) { expect(f.page, f.title).toBe(FRAME[f.route]); continue }
        const page = own.find((p) => p.route === f.route)
        expect(page, `${i.stageCode}: ${f.title} -> ${f.route}`).toBeTruthy()
        expect(f.page, f.title).toBe(page?.label)
      }
    }
  })
  it('never repeats a feature within a phase', () => {
    for (const i of LIVING_INTROS) expect(new Set(i.features.map((f) => f.route)).size, i.stageCode).toBe(i.features.length)
  })
  it('names no real company, person or "AI"', () => {
    const all = JSON.stringify(LIVING_INTROS)
    expect(all).not.toMatch(/Entrata|Campus Apartments|Mycroft|Winston|\bAI\b|language model/)
  })
})
